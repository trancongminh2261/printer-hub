using printer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static printer.CoreContant;
using System.Windows.Forms;
using printer.Utilities;
using MaterialDesignThemes.Wpf;
using printer.Views.Controls;
using System.Drawing.Printing;
using System.Collections.ObjectModel;
using System.Windows.Media.Media3D;
using System.IO;
using LibUsbDotNet.Main;
using LibUsbDotNet;
using InTheHand.Net.Sockets;
using InTheHand.Net.Bluetooth;
using InTheHand.Net;
using System.Net;
using printer.Views;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Printing;
using System.Drawing;
using System.Runtime.InteropServices.ComTypes;
using MonaPrinterHub.Models;

namespace printer.ViewModels
{
    public class PrinterListControlViewModel : ViewModelBase
    {
        private Auth _auth;
        public Action<string> OnHostFound { get; set; }
        public Action ShowLoadingAction { get; set; }
        public Action<string> HideLoadingAction { get; set; }

        public Auth Auth
        {
            get => _auth;
            set
            {
                if (_auth != value)
                {
                    _auth = value;
                    OnPropertyChanged(nameof(Auth));
                }
            }
        }

        private int _connectType = 1;

        public int ConnectType
        {
            get => _connectType - 1;
            set
            {
                _connectType = value + 1;
                OnPropertyChanged(nameof(ConnectType));
                OnPropertyChanged(nameof(IsShowAddNewButton));
                GetData();
            }
        }

        public int PrinterMode { get; set; }

        public bool IsShowAddNewButton { get => _connectType != (int)CoreContant.TypeConnect.USB; }

        private ObservableCollection<PrinterDevice> _printerList = new ObservableCollection<PrinterDevice>();

        public ObservableCollection<PrinterDevice> PrinterList
        {
            get => _printerList;
            set
            {
                if (value == null)
                    value = new ObservableCollection<PrinterDevice>();

                if (_printerList != value)
                {
                    _printerList = value;
                    OnPropertyChanged(nameof(PrinterList));
                }
            }
        }

        public IEnumerable<string> PaperSize => new[] { "40mm", "50mm", "58mm", "80mm" };
        public IEnumerable<PrinterMode> PrinterType => new[] { new PrinterMode() { Name = "ESC/POS", Id = 1 }, new PrinterMode() { Name = "ZPL", Id = 2 }, new PrinterMode() { Name = "TSPL", Id = 3 }, new PrinterMode() { Name = "ESC GSv0", Id = 4 } };

        private List<Station> _stations;
        public List<Station> Stations
        {
            get => _stations;
            set
            {
                if(_stations != value)
                {
                    _stations = value;
                    OnPropertyChanged(nameof(Stations));
                }
            }
        }

        private async Task GetStations()
        {
            Stations = new List<Station>();
            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                httpClient.DefaultRequestHeaders.Add(CoreContant.REQUEST_HEADER_KEY, _auth.secret_key.Trim());
                // Tạo URL đầy đủ với tham số
                string branch_id = _auth.branch_id.ToString();
                string apiUrl = $"{CoreContant.DOMAIN_FNB}/api/Station/by-secret-key?branch_id={branch_id}";

                // Gửi request GET
                HttpResponseMessage response = await httpClient.GetAsync(apiUrl);
                if (response.IsSuccessStatusCode)
                {
                    string responseContent = await response.Content.ReadAsStringAsync();
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };
                    
                    if (!string.IsNullOrWhiteSpace(responseContent))
                    {
                        var responseAPI = JsonSerializer.Deserialize<AppListDataDomainResult<Station>>(responseContent, options);
                        if (responseAPI != null)
                        {
                            Stations.Add(new Station
                            {
                                id = null,
                                name = "-- Không có --"
                            });
                            Stations.AddRange(responseAPI?.Data.ToList());
                            
                        }
                    }
                }
                else
                {
                    string errorContent = await response.Content.ReadAsStringAsync();

                    // Optional: parse error JSON nếu có format cố định
                    string errorMessage = $"Lỗi API: {(int)response.StatusCode} {response.ReasonPhrase}";

                    if (!string.IsNullOrWhiteSpace(errorContent))
                    {
                        // Nếu nội dung lỗi là JSON có message cụ thể, bạn có thể parse như bên dưới:
                        try
                        {
                            var errorObj = JsonSerializer.Deserialize<Dictionary<string, string>>(errorContent);
                            if (errorObj != null && errorObj.ContainsKey("message"))
                            {
                                errorMessage += $"\nChi tiết: {errorObj["message"]}";
                            }
                            else
                            {
                                errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                            }
                        }
                        catch
                        {
                            errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                        }
                    }

                }
            }
        }

        public async void GetData()
        {
            try
            {
                ShowLoadingAction?.Invoke();
                await GetStations();
                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", _auth.secret_key.Trim());
                    // Tạo URL đầy đủ với tham số
                    string apiUrl = $"{CoreContant.DOMAIN_FNB}/api/printerdevice?branch_id={_auth.branch_id}&type={PrinterMode}&type_connect={_connectType}";

                    // Gửi request GET
                    HttpResponseMessage response = await httpClient.GetAsync(apiUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        string responseContent = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        };

                        if (!string.IsNullOrWhiteSpace(responseContent))
                        {
                            var responseAPI = JsonSerializer.Deserialize<AppListDataDomainResult<PrinterDevice>>(responseContent, options);
                            if (responseAPI != null)
                            {
                                PrinterList = new ObservableCollection<PrinterDevice>(responseAPI.Data ?? new List<PrinterDevice>());
                            }
                        }
                        else
                        {
                            PrinterList = new ObservableCollection<PrinterDevice>();
                        }
                    }
                    else
                    {
                        string errorContent = await response.Content.ReadAsStringAsync();

                        // Optional: parse error JSON nếu có format cố định
                        string errorMessage = $"Lỗi API: {(int)response.StatusCode} {response.ReasonPhrase}";

                        if (!string.IsNullOrWhiteSpace(errorContent))
                        {
                            // Nếu nội dung lỗi là JSON có message cụ thể, bạn có thể parse như bên dưới:
                            try
                            {
                                var errorObj = JsonSerializer.Deserialize<Dictionary<string, string>>(errorContent);
                                if (errorObj != null && errorObj.ContainsKey("message"))
                                {
                                    errorMessage += $"\nChi tiết: {errorObj["message"]}";
                                }
                                else
                                {
                                    errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                                }
                            }
                            catch
                            {
                                errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                            }
                        }

                    }
                }
                HideLoadingAction?.Invoke(null);
            }
            catch (Exception ex)
            {
                HideLoadingAction?.Invoke($"Lỗi: {ex.Message}");
            }
        }

        public async void RemovePrinter(PrinterDevice printer)
        {
            try
            {
                ConfirmWindow confirmWindow = new ConfirmWindow("Bạn chắc chắn muốn xóa máy in?");
                if (!(confirmWindow.ShowDialog() ?? false))
                {
                    return;
                }
                ShowLoadingAction?.Invoke();
                if (printer.id == null)
                {
                    PrinterList.Remove(printer);
                    HideLoadingAction?.Invoke("Xóa máy in thành công");
                    return;
                }

                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", _auth.secret_key.Trim());
                    string apiUrl = $"{CoreContant.DOMAIN_FNB}/api/printerdevice/{printer.id}";

                    // Gửi request DELETE
                    HttpResponseMessage response = await httpClient.DeleteAsync(apiUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        PrinterList.Remove(printer);
                    }
                    else
                    {
                        string errorContent = await response.Content.ReadAsStringAsync();

                        // Optional: parse error JSON nếu có format cố định
                        string errorMessage = $"Lỗi API: {(int)response.StatusCode} {response.ReasonPhrase}";

                        if (!string.IsNullOrWhiteSpace(errorContent))
                        {
                            // Nếu nội dung lỗi là JSON có message cụ thể, bạn có thể parse như bên dưới:
                            try
                            {
                                var errorObj = JsonSerializer.Deserialize<Dictionary<string, string>>(errorContent);
                                if (errorObj != null && errorObj.ContainsKey("message"))
                                {
                                    errorMessage += $"\nChi tiết: {errorObj["message"]}";
                                }
                                else
                                {
                                    errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                                }
                            }
                            catch
                            {
                                errorMessage += $"\nChi tiết lỗi (raw): {errorContent}";
                            }
                        }

                    }
                }
                HideLoadingAction?.Invoke("Xóa máy in thành công");
            }
            catch (Exception ex)
            {
                HideLoadingAction?.Invoke($"Lỗi: {ex.Message}");
            }
        }

        public async void AddLanDevice(string ip)
        {
            ShowLoadingAction?.Invoke();
            await Task.Run(() =>
            {
                PrinterDevice matchedDevice = null;
                if (_connectType == (int)CoreContant.TypeConnect.LAN)
                {

                    matchedDevice = PrinterList.FirstOrDefault(d => d.printer_name == ip);

                }
                else
                {
                    using (var client = new BluetoothClient())
                    {
                        BluetoothAddress address = BluetoothAddress.Parse(ip);
                        BluetoothDeviceInfo[] devices = client.DiscoverDevices(255, true, true, true, true);
                        BluetoothDeviceInfo device = devices.FirstOrDefault(d => d.DeviceAddress == address);

                        if (!device.Authenticated)
                        {
                            Console.WriteLine("Chưa paired. Đang cố gắng pair...");

                            bool paired = BluetoothSecurity.PairRequest(device.DeviceAddress, "1234"); // Thường mật khẩu mặc định là 1234 hoặc 0000

                            if (paired)
                            {
                                Console.WriteLine("Pair thành công!");
                            }
                            else
                            {
                                BluetoothSecurity.PairRequest(device.DeviceAddress, "0000");
                                Console.WriteLine("Không thể pair thiết bị!");
                            }
                        }

                        var services = device.GetServiceRecords(BluetoothService.ObexObjectPush); // Thử trước

                        var guids = device.InstalledServices;
                        if (guids.Length == 0)
                        {
                            guids = new Guid[] { Guid.Parse("00001101-0000-1000-8000-00805f9b34fb"), Guid.Parse("00001200-0000-1000-8000-00805f9b34fb") };
                        }
                        foreach (var guid in guids)
                        {
                            try
                            {
                                Console.WriteLine(" → Service UUID: " + guid);
                                var ep = new BluetoothEndPoint(device.DeviceAddress, guid);
                                client.Connect(ep);
                                ip = (device.DeviceAddress + ":" + guid);
                                matchedDevice = PrinterList.FirstOrDefault(d => d.printer_name == ip);
                            }
                            catch
                            {
                                Console.WriteLine("Dich vu loi");
                            }
                        }
                    }
                }
                //chỉ add các thiết bị chưa từng lưu dưới DB
                if (matchedDevice == null)
                {
                    System.Windows.Application.Current.Dispatcher.InvokeAsync(new Action(() =>
                    {
                        PrinterList.Add(new PrinterDevice()
                        {
                            printer_name = ip,
                            paper_size_width = CoreContant.WITH_PAPER[0],
                            printer_mode = (int)CoreContant.printer_mode.EscPos,
                            is_color_inversion = false,
                            is_active = false,
                            branch_id = _auth.branch_id,
                            type = PrinterMode,
                            type_connect = _connectType,
                            is_open_cash_drawer = false
                        });
                    }));
                }
            });
            HideLoadingAction?.Invoke("Tạo mới thành công");
        }

        public async void PrintTest(PrinterDevice printer)
        {
            try
            {
                ShowLoadingAction?.Invoke();
                await Task.Run(() =>
                {
                    var imageUrl = "https://monafnb.monamedia.net/Uploads/Base/00ae3506-d02e-4826-8306-623c6e0e9f8c.png";

                    var imageUrls = new List<string> { imageUrl };
                    var zplDatas = new List<string>();
                    foreach (var item in imageUrls)
                    {
                        Bitmap bitmap = null;
                        try
                        {
                            using (WebClient webClient = new WebClient())
                            {
                                byte[] imageBytes = webClient.DownloadData(imageUrl);
                                using (MemoryStream ms = new MemoryStream(imageBytes))
                                {
                                    bitmap = new Bitmap(ms);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            HideLoadingAction?.Invoke("Lỗi xử lý ảnh mẫu");
                            //TrayIcon._notifyIcon.ShowBalloonTip(100, "Thông báo", "Lỗi xử lý ảnh mẫu", ToolTipIcon.Info);
                            Console.WriteLine($"❌ Lỗi tải ảnh từ: {imageUrl} — {ex.Message}");
                            return;
                        }

                        string zplCommand = PrinterHelper.ConvertBitmapToZPL(bitmap);
                        zplDatas.Add(zplCommand);
                    }

                    switch (_connectType)
                    {
                        case (int)CoreContant.PrintTypeConnect.Usb:
                            {
                                PrinterHelper.SendToPrinterUSB(printer, imageUrls, zplDatas, printer.is_open_cash_drawer ?? false);
                                break;
                            }
                        case (int)CoreContant.PrintTypeConnect.Lan:
                            {
                                PrinterHelper.SendToPrinterLAN(printer, imageUrls, zplDatas, printer.is_open_cash_drawer ?? false);
                                break;
                            }
                        case (int)CoreContant.PrintTypeConnect.Bluetooth:
                            {
                                PrinterHelper.SendToPrinterBluetooth(printer, imageUrls, zplDatas, printer.is_open_cash_drawer ?? false);
                                break;
                            }
                    }
                });

            }
            catch (Exception ex)
            {
                HideLoadingAction?.Invoke($"Lỗi: {ex.Message}");
            }
            HideLoadingAction?.Invoke("In thử thành công");
        }

        public async void UpdatePrinter(PrinterDevice printer, bool isRefresh = false, bool isShowLoading = false)
        {
            try
            {
                ShowLoadingAction?.Invoke();

                var request = new PrinterDeviceSaveRequest
                {
                    id = printer.id,
                    printer_name = printer.printer_name,
                    type = printer.type,
                    paper_size_height = printer.paper_size_height,
                    paper_size_width = printer.paper_size_width,
                    type_connect = printer.type_connect,
                    is_active = printer.is_active,
                    printer_mode = printer.printer_mode,
                    printer_vid = printer.printer_vid,
                    printer_pid = printer.printer_pid,
                    printer_instance_id = printer.printer_instance_id,
                    lan_port = printer.lan_port,
                    is_color_inversion = printer.is_color_inversion,
                    is_open_cash_drawer = printer.is_open_cash_drawer,
                    branch_id = printer.branch_id,
                    connection_timeout = printer.connection_timeout,
                    is_direct_driver = printer.is_direct_driver,
                    station_id = printer.station_id
                };

                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                    httpClient.DefaultRequestHeaders.Add("printerid", _auth.secret_key.Trim());
                    var jsonString = JsonSerializer.Serialize(request);
                    var content = new StringContent(jsonString, Encoding.UTF8, "application/json");
                    string apiUrl = $"{CoreContant.DOMAIN_FNB}/api/printerdevice/save";
                    var response = await httpClient.PostAsync(apiUrl, content);
                    if (response.IsSuccessStatusCode)
                    {
                        string responseContent = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        };

                        if (!string.IsNullOrWhiteSpace(responseContent))
                        {
                            var responseAPI = JsonSerializer.Deserialize<AppDataDomainResult<PrinterDevice>>(responseContent, options);
                            if (isRefresh)
                            {
                                GetData();
                            }
                            else
                            {
                                printer.id = responseAPI.Data.id;
                            }
                        }
                    }
                    else
                    {
                        HideLoadingAction?.Invoke("Cập nhật thất bại");
                    }
                }
            }
            catch (Exception ex)
            {
                if (isShowLoading)
                {
                    HideLoadingAction?.Invoke($"Lỗi: {ex.Message}");
                }
                else
                {
                    HideLoadingAction?.Invoke(null);
                }
            }
            if (isShowLoading)
            {
                HideLoadingAction?.Invoke("Cập nhật thành công");
            }
            else
            {
                HideLoadingAction?.Invoke(null);
            }
        }

        public async Task ScanPrinter()
        {
            try
            {
                ShowLoadingAction?.Invoke();
                switch (_connectType)
                {
                    case (int)CoreContant.TypeConnect.USB:
                        {
                            await ScanUsb();
                            break;
                        }
                    case (int)CoreContant.TypeConnect.LAN:
                        {
                            await ScanLAN();
                            break;
                        }
                    case (int)CoreContant.TypeConnect.Bluetooth:
                        {
                            await ScanBluetooth();
                            break;
                        }
                }
                HideLoadingAction?.Invoke("Quét thiết bị hoàn thành");
            }
            catch (Exception ex)
            {
                HideLoadingAction?.Invoke($"Lỗi: {ex.Message}");
            }
        }

        #region Quét mạng lan
        private async Task ScanLAN()
        {
            var (localIp, subnetMask) = GetLocalIpAndSubnet();
            if (string.IsNullOrEmpty(localIp) || string.IsNullOrEmpty(subnetMask))
                return;

            var ipList = GetAllHostsInSubnet(localIp, subnetMask);
            var tasks = new List<Task>();
            var semaphore = new SemaphoreSlim(50); // Giới hạn tối đa 50 task đồng thời

            foreach (var ip in ipList)
            {
                tasks.Add(Task.Run(async () =>
                {
                    await semaphore.WaitAsync();
                    Console.WriteLine(ip);
                    try
                    {
                        if (await PingHost(ip))
                        {
                            string printerInfo = GetPrinterInfo(ip);
                            if (!string.IsNullOrEmpty(printerInfo))
                            {
                                //OnHostFound?.Invoke(ip);
                                await System.Windows.Application.Current.Dispatcher.InvokeAsync(new Action(() =>
                                {
                                    // Tìm thiết bị có IP khớp trong danh sách API
                                    var matchedDevice = PrinterList.FirstOrDefault(d => d.printer_name == ip);

                                    //chỉ add các thiết bị chưa từng lưu dưới DB
                                    if (matchedDevice == null)
                                    {
                                        PrinterList.Add(new PrinterDevice()
                                        {
                                            printer_name = ip,
                                            paper_size_width = CoreContant.WITH_PAPER[0],
                                            printer_mode = (int)CoreContant.printer_mode.EscPos,
                                            is_color_inversion = false,
                                            is_active = false,
                                            branch_id = _auth.branch_id,
                                            type = PrinterMode,
                                            type_connect = _connectType,
                                            is_open_cash_drawer = false
                                        });
                                    }
                                }));
                            }
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            await Task.WhenAll(tasks);
        }
        private (string IpAddress, string SubnetMask) GetLocalIpAndSubnet()
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Up &&
                    ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                {
                    var ipProps = ni.GetIPProperties();
                    foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            return (ip.Address.ToString(), ip.IPv4Mask.ToString());
                        }
                    }
                }
            }
            return (null, null);
        }
        private List<string> GetAllHostsInSubnet(string ipAddress, string subnetMask)
        {
            var ip = BitConverter.ToUInt32(IPAddress.Parse(ipAddress).GetAddressBytes().Reverse().ToArray(), 0);
            var mask = BitConverter.ToUInt32(IPAddress.Parse(subnetMask).GetAddressBytes().Reverse().ToArray(), 0);
            var network = ip & mask;
            var broadcast = network | ~mask;

            var result = new List<string>();
            for (uint i = network + 1; i < broadcast; i++)
            {
                var bytes = BitConverter.GetBytes(i).Reverse().ToArray();
                result.Add(new IPAddress(bytes).ToString());
            }

            return result;
        }
        private async Task<bool> PingHost(string ip)
        {
            try
            {
                using (var ping = new Ping())
                {
                    var reply = await ping.SendPingAsync(ip, 1000);
                    return reply.Status == IPStatus.Success;
                }
            }
            catch (Exception ex)
            {
                var url = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "nhahang.ai", "scanIp.txt");
                File.AppendAllText(url, $"{DateTime.Now} - {ip}: {ex.Message}\n");
                return false;
            }
        }
        private string GetPrinterInfo(string ip)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    var result = client.ConnectAsync(ip, 9100).Wait(1000);
                    if (!result) return string.Empty;
                }
                return "Máy in khả dụng";
            }
            catch
            {
                return string.Empty;
            }
        }
        #endregion

        #region Quét bluetooth
        private Task ScanBluetooth()
        {
            return Task.Run(() =>
            {
                using (var client = new BluetoothClient())
                {
                    var devices = client.DiscoverDevices(255, true, true, true, true);

                    foreach (var device in devices)
                    {
                        // Lọc theo tên hoặc thử kết nối để kiểm tra máy in
                        if (device.DeviceName.ToLower().Contains("printer") || device.DeviceName.ToLower().Contains("pos"))
                        {
                            Console.WriteLine($"Tìm thấy: {device.DeviceName} - {device.DeviceAddress}");

                            // Nếu chưa paired thì pair
                            if (!device.Authenticated)
                            {
                                Console.WriteLine("Chưa paired. Đang cố gắng pair...");

                                bool paired = BluetoothSecurity.PairRequest(device.DeviceAddress, "1234"); // Thường mật khẩu mặc định là 1234 hoặc 0000

                                if (paired)
                                {
                                    Console.WriteLine("Pair thành công!");
                                }
                                else
                                {
                                    BluetoothSecurity.PairRequest(device.DeviceAddress, "0000");
                                    Console.WriteLine("Không thể pair thiết bị!");
                                }
                            }
                            // Cố gắng kết nối đến thiết bị qua dịch vụ Serial Port (RFCOMM)

                            try
                            {
                                Console.WriteLine("Đang lấy danh sách dịch vụ...");
                                var services = device.GetServiceRecords(BluetoothService.ObexObjectPush); // Thử trước

                                var guids = device.InstalledServices;
                                if (guids.Length == 0)
                                {
                                    guids = new Guid[] { Guid.Parse("00001101-0000-1000-8000-00805f9b34fb"), Guid.Parse("00001200-0000-1000-8000-00805f9b34fb") };
                                }
                                foreach (var guid in guids)
                                {
                                    try
                                    {
                                        Console.WriteLine(" → Service UUID: " + guid);
                                        var ep = new BluetoothEndPoint(device.DeviceAddress, guid);
                                        client.Connect(ep);
                                        var matchedDevice = PrinterList.FirstOrDefault(d => d.printer_name == (device.DeviceAddress + ":" + guid));

                                        //chỉ add các thiết bị chưa từng lưu dưới DB
                                        if (matchedDevice == null)
                                        {
                                            System.Windows.Application.Current.Dispatcher.InvokeAsync(new Action(() =>
                                            {
                                                PrinterList.Add(new PrinterDevice()
                                                {
                                                    printer_name = device.DeviceAddress + ":" + guid,
                                                    paper_size_width = CoreContant.WITH_PAPER[0],
                                                    printer_mode = (int)CoreContant.printer_mode.EscPos,
                                                    is_color_inversion = false,
                                                    is_active = false,
                                                    branch_id = _auth.branch_id,
                                                    type = PrinterMode,
                                                    type_connect = _connectType,
                                                    is_open_cash_drawer = false
                                                });
                                            }));
                                        }
                                    }
                                    catch
                                    {
                                        Console.WriteLine("Dich vu loi");
                                    }
                                }

                                Console.WriteLine("Đã xong thiết bị: " + device.DeviceName);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Lỗi khi lấy dịch vụ: {ex.Message}");
                            }

                        }
                    }
                }
            });
        }
        #endregion

        #region Quét USB
        private Task ScanUsb()
        {
            return Task.Run(() =>
            {
                foreach (UsbRegistry usbRegistry in UsbDevice.AllDevices)
                {
                    if (usbRegistry != null)
                    {
                        // Tìm thiết bị máy in dựa trên Vendor ID và Product ID
                        UsbDeviceFinder usbFinder = new UsbDeviceFinder(usbRegistry.Vid, usbRegistry.Pid);
                        using (UsbDevice printerDevice = UsbDevice.OpenUsbDevice(usbFinder))
                        {
                            if (printerDevice != null)
                            {
                                // instanceId nằm ở vị trí 2 trong DevicePath (nhớ là trong code vị trí bắt đầu từ 0 nha :v)
                                var instanceId = usbRegistry.DevicePath.Split('#')[2];
                                // Tìm thiết bị có IP khớp trong danh sách API
                                var matchedDevice = PrinterList.FirstOrDefault(x => x.printer_vid == usbRegistry.Vid && x.printer_pid == usbRegistry.Pid && x.printer_instance_id == instanceId);

                                //chỉ add các thiết bị chưa từng lưu dưới DB
                                if (matchedDevice == null)
                                {
                                    System.Windows.Application.Current.Dispatcher.InvokeAsync(new Action(() =>
                                    {
                                        PrinterList.Add(new PrinterDevice()
                                        {
                                            printer_name = usbRegistry.Name,
                                            printer_vid = usbRegistry.Vid,
                                            printer_pid = usbRegistry.Pid,
                                            printer_instance_id = instanceId,
                                            paper_size_width = CoreContant.WITH_PAPER[0],
                                            printer_mode = (int)CoreContant.printer_mode.EscPos,
                                            is_color_inversion = false,
                                            is_active = false,
                                            branch_id = _auth.branch_id,
                                            type = PrinterMode,
                                            type_connect = _connectType,
                                            is_open_cash_drawer = false
                                        });
                                    }));
                                }
                            }
                        }
                    }
                }

                LocalPrintServer localPrintServer = new LocalPrintServer();
                PrintQueueCollection printQueues = localPrintServer.GetPrintQueues();

                foreach (PrintQueue queue in printQueues)
                {
                    string printer_name = queue.Name + ":" + queue.QueuePort.Name;
                    var matchedDevice = PrinterList.FirstOrDefault(x => x.printer_name == printer_name);

                    //chỉ add các thiết bị chưa từng lưu dưới DB
                    if (matchedDevice == null)
                    {
                        System.Windows.Application.Current.Dispatcher.InvokeAsync(new Action(() =>
                        {
                            PrinterList.Add(new PrinterDevice()
                            {
                                printer_name = printer_name,
                                paper_size_width = CoreContant.WITH_PAPER[0],
                                printer_mode = (int)CoreContant.printer_mode.EscPos,
                                is_color_inversion = false,
                                is_active = false,
                                branch_id = _auth.branch_id,
                                type = PrinterMode,
                                type_connect = _connectType,
                                is_open_cash_drawer = false
                            });
                        }));
                    }
                }
            });
        }
        #endregion        
    }
}



