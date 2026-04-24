using printer.Models;
using printer.Utilities;
using printer.Views.Controls;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using MonaPrinterHub.Models;

namespace printer.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        // Khóa xử lý in tuần tự cho từng máy in (các máy in khác chạy song song)
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _printerLocks
                = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        
        // Long polling service
        private PrintPollingService _printPollingService;
        private PrintCommandProcessor _printCommandProcessor;
        
        public System.Windows.Controls.RichTextBox LogWriter { get; set; }

        private bool _isDialogOpen;
        public bool IsDialogOpen
        {
            get => _isDialogOpen;
            set
            {
                _isDialogOpen = value;
                OnPropertyChanged();
            }
        }

        private System.Windows.Controls.UserControl _dialogView;
        public System.Windows.Controls.UserControl DialogView
        {
            get => _dialogView;
            set
            {
                _dialogView = value;
                OnPropertyChanged();
            }
        }

        private bool _isDrawerOpen;
        public bool IsDrawerOpen
        {
            get => _isDrawerOpen;
            set
            {
                _isDrawerOpen = value;
                OnPropertyChanged();
            }
        }

        private string _currentViewTitle = "Hóa đơn";
        public string CurrentViewTitle
        {
            get => _currentViewTitle;
            set
            {
                _currentViewTitle = value;
                OnPropertyChanged();
            }
        }
        public Auth auth { get; set; }
        private Brush _borderColor = new SolidColorBrush(Color.FromArgb(255, 243, 202, 73));
        public Brush BorderColor
        {
            get => _borderColor;
            set
            {
                if (value != _borderColor)
                {
                    _borderColor = value;
                    OnPropertyChanged(nameof(BorderColor));
                }
            }
        }

        private Brush _bakcgroundColor = new SolidColorBrush(Color.FromArgb(230, 72, 28, 4));
        public Brush BackgroundColor
        {
            get => _bakcgroundColor;
            set
            {
                if (value != _bakcgroundColor)
                {
                    _bakcgroundColor = value;
                    OnPropertyChanged(nameof(BackgroundColor));
                }
            }
        }

        #region Xử lý in qua long polling với PrintCommandProcessor
        /// <summary>
        /// Khởi tạo và bắt đầu long polling dùng PrintPollingService
        /// </summary>
        public void InitializePrintPolling()
        {
            try
            {
                if (auth == null)
                {
                    LogToUI("Lỗi: Tenant không được khởi tạo", isError: true);
                    return;
                }

                _printCommandProcessor = new PrintCommandProcessor();
                _printPollingService = new PrintPollingService(new Auth 
                { 
                    branch_id = auth.branch_id, 
                    account_id = auth.account_id,
                    secret_key = auth.secret_key
                });

                // Subscribe tới events
                _printPollingService.OnPrintCommandReceived += PrintPollingService_OnPrintCommandReceived;
                _printPollingService.OnPrintStatusChanged += PrintPollingService_OnPrintStatusChanged;

                // Bắt đầu polling (mặc định 5 giây)
                _printPollingService.StartPolling(pollIntervalSeconds: 5);
                LogToUI("✓ Long polling đã khởi động", isError: false);
            }
            catch (Exception ex)
            {
                LogToUI($"Lỗi khởi tạo polling: {ex.Message}", isError: true);
            }
        }

        /// <summary>
        /// Dừng polling khi đóng ứng dụng
        /// </summary>
        public void StopPrintPolling()
        {
            try
            {
                _printPollingService?.StopPolling();
                LogToUI("✓ Long polling đã dừng", isError: false);
            }
            catch (Exception ex)
            {
                LogToUI($"Lỗi dừng polling: {ex.Message}", isError: true);
            }
        }

        /// <summary>
        /// Xử lý sự kiện nhận lệnh in từ long polling
        /// Sử dụng deduplication để tránh xử lý lệnh trùng lặp
        /// </summary>
        private void PrintPollingService_OnPrintCommandReceived(object sender, PrintCommandEventArgs args)
        {
            if (args?.Command == null)
                return;

            try
            {
                var command = args.Command;
                int commandId = command.id ?? 0;

                // Đánh dấu command bắt đầu xử lý
                // Nếu đã có command khác xử lý, bỏ qua
                if (!_printPollingService.MarkCommandAsProcessing(commandId))
                {
                    LogToUI($"⚠️ Command #{commandId} đã đang được xử lý - bỏ qua", isError: false);
                    return;
                }

                // Log thông tin lệnh in
                var printTypeText = GetPrintTypeName(command.print_type);
                LogToUI($"[{DateTime.Now:HH:mm:ss}] Nhận lệnh in #{commandId} - Loại: {printTypeText}");

                // Hiển thị notification
                System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
                {
                    TrayIcon._notifyIcon?.ShowBalloonTip(3000, "Lệnh in mới", $"Đang xử lý: {printTypeText}", ToolTipIcon.Info);
                });

                // Xử lý in bất đồng bộ (fire-and-forget)
                // Nhưng vẫn tracking để cleanup sau khi xong
                _ = HandlePrintCommandAsync(command);
            }
            catch (Exception ex)
            {
                LogToUI($"❌ Lỗi event handler: {ex.Message}", isError: true);
            }
        }

        /// <summary>
        /// Xử lý sự kiện cập nhật trạng thái in
        /// </summary>
        private void PrintPollingService_OnPrintStatusChanged(object sender, PrintStatusEventArgs args)
        {
            try
            {
                var statusText = args.Success ? "✅ In thành công" : "❌ In thất bại";
                var message = $"Lệnh #{args.CommandId}: {statusText} - {args.Message}";
                LogToUI($"[{DateTime.Now:HH:mm:ss}] {message}", isError: !args.Success);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi xử lý status update: {ex.Message}");
            }
        }

        /// <summary>
        /// Xử lý lệnh in đồng bộ từ PrintCommand
        /// Đảm bảo luôn update status và unmark processing để tránh vòng lặp vô tận + trùng lặp
        /// </summary>
        private async Task HandlePrintCommandAsync(PrintCommand command)
        {
            if (command == null)
                return;

            int commandId = command.id ?? 0;
            string errorMessage = null;
            PrinterDevice printer = null;
            SemaphoreSlim sem = null;
            string printerKey = null;

            try
            {
                // 1. Lấy thông tin máy in
                printer = JsonSerializer.Deserialize<PrinterDevice>(command.printer_device_json);
                if (printer == null)
                    throw new Exception("Invalid printer data format");

                if (printer == null)
                {
                    errorMessage = "Printer not found for this command";
                    LogToUI($"❌ Lỗi: Không tìm thấy máy in cho lệnh #{commandId} - Cập nhật status = 3 (Failed)", isError: true);
                    return;
                }

                // 2. Lấy khóa xử lý cho máy in này (để in tuần tự trong từng máy)
                printerKey = GetPrinterKey(printer);
                sem = _printerLocks.GetOrAdd(printerKey, _ => new SemaphoreSlim(1, 1));

                // 3. Chờ có quyền xử lý (timeout 20 giây)
                if (!await sem.WaitAsync(TimeSpan.FromSeconds(20)))
                {
                    errorMessage = "Printer is too busy - timeout after 20 seconds";
                    LogToUI($"⏱️ Timeout: Máy in {printer.printer_name} bận quá lâu - Cập nhật status = 3 (Failed)", isError: true);
                    return;
                }

                try
                {
                    // 4. Xử lý in qua PrintPollingService.ProcessPrintAsync (wrapper method)
                    // Phương thức này:
                    // - Gọi ProcessPrintCommandAsync (logic in thực tế)
                    // - Fire OnPrintStatusChanged event
                    // - Handle errors properly
                    LogToUI($"[{DateTime.Now:HH:mm:ss}] Đang in #{commandId} trên {printer.printer_name}");
                    
                    var success = await _printPollingService.ProcessPrintAsync(command);

                    if (success)
                    {
                        LogToUI($"[{DateTime.Now:HH:mm:ss}] ✅ In #{commandId} thành công", isError: false);
                    }
                    else
                    {
                        errorMessage = "Print execution failed";
                        LogToUI($"[{DateTime.Now:HH:mm:ss}] ❌ In #{commandId} thất bại", isError: true);
                    }
                }
                finally
                {
                    // 5. Giải phóng khóa cho máy in
                    if (sem != null)
                    {
                        try
                        {
                            sem.Release();
                        }
                        catch (SemaphoreFullException)
                        {
                            Debug.WriteLine($"Semaphore đã được release cho {printerKey}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = $"Exception: {ex.GetType().Name} - {ex.Message}";
                LogToUI($"❌ Lỗi xử lý in #{commandId}: {errorMessage}", isError: true);
                Debug.WriteLine($"[HandlePrintCommandAsync] Full exception: {ex.StackTrace}");
            }
            finally
            {
                // CRITICAL #1: Luôn update status nếu có lỗi xảy ra
                // Điều này ngăn chặn vòng lặp vô tận nếu một lệnh không thể được xử lý
                if (errorMessage != null)
                {
                    try
                    {
                        LogToUI($"[{DateTime.Now:HH:mm:ss}] Cập nhật status = 3 (Failed) cho lệnh #{commandId}: {errorMessage}");
                        await _printCommandProcessor.UpdatePrintStatusAsync(
                            commandId, 
                            3, 
                            errorMessage,
                            auth?.secret_key ?? "",
                            auth?.branch_id ?? 0,
                            auth?.account_id ?? 0
                        );
                    }
                    catch (Exception updateEx)
                    {
                        LogToUI($"❌ Lỗi cập nhật status API cho lệnh #{commandId}: {updateEx.Message}", isError: true);
                        Debug.WriteLine($"[UpdatePrintStatus] Failed: {updateEx.StackTrace}");
                    }
                }

                // CRITICAL #2: Luôn unmark processing để dedup hoạt động
                // Nếu không unmark, command sẽ bị lock mãi mãi
                try
                {
                    _printPollingService.UnmarkCommandAsProcessing(commandId);
                    LogToUI($"[{DateTime.Now:HH:mm:ss}] Hoàn thành xử lý lệnh #{commandId}", isError: false);
                }
                catch (Exception unmmarkEx)
                {
                    Debug.WriteLine($"[UnmarkProcessing] Failed for command {commandId}: {unmmarkEx.Message}");
                }
            }
        }

        /// <summary>
        /// Fetch printer theo ID từ API
        /// </summary>
        private async Task<PrinterDevice> FetchPrinterByIdAsync(int printerId, CancellationToken cancellationToken = default)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var url = $"{CoreContant.DOMAIN_FNB}/api/printerdevice/{printerId}";
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", auth?.secret_key?.Trim() ?? "");

                    var response = await httpClient.GetAsync(url, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var result = JsonSerializer.Deserialize<ApiResponse<PrinterDevice>>(content, options);
                        return result?.data;
                    }
                    Debug.WriteLine($"API error getting printer {printerId}: {response.StatusCode}");
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"Timeout: FetchPrinterByIdAsync for printer {printerId}");
                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi FetchPrinterByIdAsync: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Fetch máy in mặc định của station
        /// </summary>
        private async Task<PrinterDevice> FetchDefaultPrinterByStationAsync(int stationId, CancellationToken cancellationToken = default)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var url = $"{CoreContant.DOMAIN_FNB}/api/station/{stationId}/printer";
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", auth?.secret_key?.Trim() ?? "");

                    var response = await httpClient.GetAsync(url, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var result = JsonSerializer.Deserialize<ApiResponse<PrinterDevice>>(content, options);
                        return result?.data;
                    }
                    Debug.WriteLine($"API error getting printer for station {stationId}: {response.StatusCode}");
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"Timeout: FetchDefaultPrinterByStationAsync for station {stationId}");
                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi FetchDefaultPrinterByStationAsync: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Fetch máy in mặc định (máy in đầu tiên của branch)
        /// </summary>
        private async Task<PrinterDevice> FetchDefaultPrinterAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var branchId = auth?.branch_id ?? 0;
                    var url = $"{CoreContant.DOMAIN_FNB}/api/printerdevice?branch_id={branchId}&limit=1";
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", auth?.secret_key?.Trim() ?? "");

                    var response = await httpClient.GetAsync(url, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var result = JsonSerializer.Deserialize<ApiResponse<List<PrinterDevice>>>(content, options);
                        return result?.data?.FirstOrDefault();
                    }
                    Debug.WriteLine($"API error getting default printer: {response.StatusCode}");
                    return null;
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine($"Timeout: FetchDefaultPrinterAsync");
                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lỗi FetchDefaultPrinterAsync: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// API response wrapper
        /// </summary>
        private class ApiResponse<T>
        {
            public T data { get; set; }
            public string message { get; set; }
            public int statusCode { get; set; }
        }

        /// <summary>
        /// Tạo khóa unique cho máy in để xử lý tuần tự
        /// </summary>
        private string GetPrinterKey(PrinterDevice printer)
        {
            if (printer == null)
                return "UNKNOWN";

            switch (printer.type_connect)
            {
                case 1:
                    return $"USB:{printer.printer_name}";      // USB
                case 2:
                    return $"LAN:{printer.lan_port}";          // LAN
                case 3:
                    return $"BT:{printer.printer_name}";       // Bluetooth
                default:
                    return $"OTHER:{printer.printer_name}";
            }
        }

        /// <summary>
        /// Lấy tên loại in
        /// </summary>
        private string GetPrintTypeName(int? printType)
        {
            switch (printType)
            {
                case 1:
                    return "Hóa đơn";
                case 2:
                    return "Tem";
                case 3:
                    return "Phiếu bếp";
                default:
                    return "Không xác định";
            }
        }

        /// <summary>
        /// Ghi log lên UI
        /// </summary>
        private void LogToUI(string message, bool isError = false)
        {
            try
            {
                System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
                {
                    if (LogWriter != null)
                    {
                        LogWriter.AppendText($"{(isError ? "❌" : "ℹ️")} {message}\n");
                        LogWriter.ScrollToEnd();
                    }
                });
            }
            catch
            {
                Debug.WriteLine(message);
            }
        }
        #endregion

    }
}

