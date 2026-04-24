using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LibUsbDotNet;
using LibUsbDotNet.Main;

namespace printer
{
    /// <summary>
    /// Quản lý thiết bị USB mà KHÔNG cần Zadig
    /// 
    /// Phương pháp kết nối USB trực tiếp sử dụng LibUsbDotNet
    /// - Không cần cài đặt driver qua Zadig
    /// - Không xung đột với ứng dụng cũ
    /// - Kết nối trực tiếp qua VID + PID
    /// </summary>
    public class UsbPrinterManager
    {
        /// <summary>
        /// Quét tất cả thiết bị USB có sẵn
        /// </summary>
        public static List<UsbDevice> ScanAllUsbDevices()
        {
            var devices = new List<UsbDevice>();
            Console.WriteLine("📡 Đang quét thiết bị USB...");

            try
            {
                foreach (UsbRegistry usbRegistry in UsbDevice.AllDevices)
                {
                    if (usbRegistry != null)
                    {
                        UsbDeviceFinder usbFinder = new UsbDeviceFinder(usbRegistry.Vid, usbRegistry.Pid);
                        using (UsbDevice device = UsbDevice.OpenUsbDevice(usbFinder))
                        {
                            if (device != null)
                            {
                                devices.Add(device);
                                Console.WriteLine($"✅ Tìm thấy: {usbRegistry.Name} (VID: {usbRegistry.Vid:X4}, PID: {usbRegistry.Pid:X4})");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi quét USB: {ex.Message}");
            }

            Console.WriteLine($"📊 Tìm thấy {devices.Count} thiết bị USB");
            return devices;
        }

        /// <summary>
        /// Tìm thiết bị USB cụ thể bằng VID + PID
        /// </summary>
        public static bool TryConnectUsbPrinter(int vendorId, int productId, string instanceId = null)
        {
            try
            {
                UsbDeviceFinder finder = new UsbDeviceFinder(vendorId, productId, instanceId);
                UsbDevice device = UsbDevice.OpenUsbDevice(finder);

                if (device == null)
                {
                    Console.WriteLine($"❌ Không tìm thấy máy in USB (VID: {vendorId:X4}, PID: {productId:X4})");
                    return false;
                }

                IUsbDevice wholeDevice = device as IUsbDevice;
                if (wholeDevice != null)
                {
                    wholeDevice.SetConfiguration(1);
                    wholeDevice.ClaimInterface(0);
                }

                Console.WriteLine($"✅ Đã kết nối máy in USB thành công!");
                device.Close();
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi kết nối USB: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Hướng dẫn tìm VID/PID của máy in USB
        /// 
        /// CÁCH LÀM KHÔNG CẦN ZADIG:
        /// 
        /// 1. Kết nối máy in qua USB
        /// 
        /// 2. Mở Device Manager (Win + X > Device Manager)
        ///    - Tìm máy in trong "Printers" hoặc "Other devices"
        ///    - Chuột phải > Properties
        ///    - Tab "Details" > Property: "Device Instance Path"
        ///    - Format: USB\VID_XXXX&PID_YYYY\...
        ///    - Lấy XXXX là Vendor ID, YYYY là Product ID
        /// 
        /// 3. Hoặc dùng PowerShell:
        ///    Get-PnpDevice | Where-Object {$_.FriendlyName -like "*Printer*"} | Select-Object InstanceId
        /// 
        /// 4. Lưu VID + PID vào cơ sở dữ liệu
        /// 
        /// 5. Dùng LibUsbDotNet để kết nối trực tiếp mà KHÔNG cần Zadig!
        /// </summary>
        public static void PrintHowToFindVidPid()
        {
            var help = @"
╔════════════════════════════════════════════════════════════╗
║     HƯỚNG DẪN TÌM VID/PID KHÔNG CẦN ZADIG                  ║
╚════════════════════════════════════════════════════════════╝

📌 CÁCH 1: Dùng Device Manager (Đơn giản nhất)
────────────────────────────────────────────────
1. Kết nối máy in USB
2. Nhấn Win + X → Device Manager
3. Tìm máy in (tên hoặc ""Other devices"")
4. Chuột phải → Properties
5. Tab ""Details"" → Property dropdown → ""Device Instance Path""
   Ví dụ: USB\VID_04A9&PID_2220\...
   → VID = 04A9 (dạng hex) = 1193 (dạng dec)
   → PID = 2220 (dạng hex) = 8736 (dạng dec)

📌 CÁCH 2: Dùng PowerShell (Nhanh hơn)
─────────────────────────────────────
Mở PowerShell rồi chạy:
  Get-PnpDevice | Where-Object {$_.FriendlyName -like ""*Printer*""} | 
    ForEach-Object {Get-PnpDeviceProperty -InstanceId $_.InstanceId -KeyName DEVPKEY_Device_InstanceId}

📌 CÁCH 3: Dùng Python (Để script tự động)
────────────────────────────────────────
pip install pyusb
python:
    import usb.core
    devices = usb.core.find(find_all=True)
    for dev in devices:
        print(f""VID: {dev.idVendor:04x}, PID: {dev.idProduct:04x}"")

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

✨ LỢI ÍCH KHÔNG DÙNG ZADIG:
✅ Không xung đột với ứng dụng cũ
✅ Không cần cài driver riêng
✅ Kết nối trực tiếp qua LibUsbDotNet
✅ Hoạt động ổn định, nhanh chóng
";
            Console.WriteLine(help);
        }

        /// <summary>
        /// Kiểm tra xem thiết bị có hỗ trợ USB không?
        /// </summary>
        public static bool IsUsbAvailable()
        {
            try
            {
                var devices = UsbDevice.AllDevices;
                return devices.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra thiết bị USB cụ thể có online không
        /// </summary>
        public static bool IsUsbDeviceOnline(int vendorId, int productId, string instanceId = null)
        {
            try
            {
                UsbDeviceFinder finder = new UsbDeviceFinder(vendorId, productId, instanceId);
                UsbDevice device = UsbDevice.OpenUsbDevice(finder);

                if (device != null)
                {
                    device.Close();
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
