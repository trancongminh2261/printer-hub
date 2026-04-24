using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using MonaPrinterHub.Models;
using printer.Models;

namespace printer.Utilities
{
    /// <summary>
    /// Coordinator service quản lý toàn bộ workflow in
    /// 1. Long polling: lấy danh sách lệnh in từ API
    /// 2. Processing: xử lý in với retry logic
    /// 3. Status update: cập nhật trạng thái lên API
    /// </summary>
    public class PrintCommandCoordinator
    {
        private readonly PrintCommandProcessor _processor;
        private readonly PrintCommandPollingService _pollingService;
        private readonly Func<int, PrinterDevice> _printerSelector;
        private readonly int _branchId;
        private readonly int _accountId;
        private readonly string _secretKey;

        /// <summary>
        /// Event khi bắt đầu xử lý lệnh
        /// </summary>
        public event EventHandler<PrintCommand> OnProcessingStarted;

        /// <summary>
        /// Event khi hoàn thành xử lý lệnh
        /// </summary>
        public event EventHandler<(PrintCommand Command, bool Success)> OnProcessingCompleted;

        /// <summary>
        /// Event khi xảy ra lỗi
        /// </summary>
        public event EventHandler<(PrintCommand Command, Exception Error)> OnProcessingError;

        public PrintCommandCoordinator(
            int branchId,
            int accountId,
            string secretKey,
            Func<int, PrinterDevice> printerSelector,
            PrintCommandProcessorConfig processorConfig = null,
            PollingServiceConfig pollingConfig = null,
            HttpClient httpClient = null)
        {
            _branchId = branchId;
            _accountId = accountId;
            _secretKey = secretKey;
            _printerSelector = printerSelector ?? throw new ArgumentNullException(nameof(printerSelector));

            _processor = new PrintCommandProcessor(httpClient, processorConfig);
            _pollingService = new PrintCommandPollingService(_processor, pollingConfig);

            // Subscribe to polling events
            _pollingService.OnPrintCommandsReceived += HandlePrintCommandsReceived;
            _pollingService.OnPollingError += HandlePollingError;
        }

        /// <summary>
        /// Start the print command processing system
        /// </summary>
        public void Start()
        {
            LogMessage("🚀 Print Command Coordinator starting...");
            _pollingService.StartPolling(_branchId, _accountId, _secretKey);
        }

        /// <summary>
        /// Stop the print command processing system
        /// </summary>
        public void Stop()
        {
            LogMessage("🛑 Print Command Coordinator stopping...");
            _pollingService.StopPolling();
        }

        /// <summary>
        /// Handle incoming print commands
        /// </summary>
        private async void HandlePrintCommandsReceived(object sender, PrintCommandsReceivedEventArgs e)
        {
            if (e.Commands == null || e.Commands.Count == 0)
                return;

            LogMessage($"📥 Processing {e.Commands.Count} command(s)...");

            // Process commands sequentially to avoid overwhelming printer
            foreach (var command in e.Commands)
            {
                try
                {
                    OnProcessingStarted?.Invoke(this, command);

                    // Select printer for this command
                    var printer = _printerSelector(command.station_id ?? 0);
                    if (printer == null)
                    {
                        LogMessage($"⚠ No printer found for station {command.station_id}");
                        await _processor.UpdatePrintStatusAsync(
                            command.id ?? 0,
                            3,
                            $"No printer configured for station {command.station_id}",
                            _secretKey,
                            _branchId,
                            _accountId);
                        OnProcessingCompleted?.Invoke(this, (command, false));
                        continue;
                    }

                    // Process print command with retry logic
                    bool success = await _processor.ProcessPrintCommandAsync(
                        command,
                        printer,
                        _secretKey,
                        _branchId,
                        _accountId);

                    OnProcessingCompleted?.Invoke(this, (command, success));
                }
                catch (Exception ex)
                {
                    LogMessage($"✗ Error processing command {command?.id}: {ex.Message}");
                    OnProcessingError?.Invoke(this, (command, ex));

                    // Try to update status on API
                    try
                    {
                        await _processor.UpdatePrintStatusAsync(
                            command?.id ?? 0,
                            3,
                            $"Error: {ex.Message}",
                            _secretKey,
                            _branchId,
                            _accountId);
                    }
                    catch { /* Ignore errors on status update */ }
                }
            }

            LogMessage($"✓ Batch processing completed");
        }

        /// <summary>
        /// Handle polling errors
        /// </summary>
        private void HandlePollingError(object sender, Exception ex)
        {
            LogMessage($"⚠ Polling service error: {ex.Message}");
        }

        /// <summary>
        /// Check if coordinator is running
        /// </summary>
        public bool IsRunning => _pollingService.IsRunning;

        /// <summary>
        /// Get current polling status
        /// </summary>
        public (bool IsRunning, int CurrentDelayMs, int ErrorCount) GetStatus()
        {
            return (
                _pollingService.IsRunning,
                _pollingService.CurrentDelayMs,
                _pollingService.ErrorCount);
        }

        /// <summary>
        /// Helper method for logging
        /// </summary>
        private void LogMessage(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[PrintCommandCoordinator] {message}");
        }
    }
}
