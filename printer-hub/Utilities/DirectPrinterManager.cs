//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.IO.Ports;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using MonaPrinterHub.Models;

//namespace printer.Utilities
//{
//    /// <summary>
//    /// Quản lý kết nối Direct/POS (máy in tích hợp)
//    /// 
//    /// TÌNH TRẠNG: DRAFT - Chờ thoả thuận về loại POS + protocol
//    /// 
//    /// Những loại POS có máy in tích hợp:
//    /// 1. POS qua Serial Port (COM1, COM2, etc)
//    /// 2. POS qua TCP/IP internal
//    /// 3. POS qua USB HID
//    /// 4. POS qua API (tùy theo nhà cung cấp)
//    /// </summary>
//    public class DirectPrinterManager
//    {
//        /// <summary>
//        /// Gửi lệnh in đến máy POS có máy in tích hợp
//        /// </summary>
//        public static bool SendToPOSPrinter(PrinterDevice printer, List<string> imageUrls, List<string> zplDatas, bool isAllowOpenCash)
//        {
//            Console.WriteLine("⚠️ Direct/POS connection chưa triển khai");
//            Console.WriteLine("📝 Cần xác định:");
//            Console.WriteLine("   1. Loại POS (Serial/TCP/USB/API)");
//            Console.WriteLine("   2. Protocol/format lệnh");
//            Console.WriteLine("   3. Địa chỉ kết nối (COM port / IP / serial number)");
//            return false;
//        }

//        #region Serial Port (Nếu dùng COM port)
//        /// <summary>
//        /// Ví dụ: Kết nối qua Serial Port
//        /// </summary>
//        public static bool SendViaSerialPort(string portName, List<string> imageUrls, bool isOpenCashDrawer = false)
//        {
//            try
//            {
//                using (SerialPort port = new SerialPort(portName, 9600, Parity.None, 8, StopBits.One))
//                {
//                    port.Open();
//                    Console.WriteLine($"✅ Kết nối {portName} thành công");

//                    // TODO: Tùy vào loại POS, gửi lệnh khác nhau
//                    // Ví dụ ESC/POS qua serial:
//                    foreach (var imageUrl in imageUrls)
//                    {
//                        // Download ảnh
//                        var bitmap = PrinterHelper.DownloadImage(imageUrl);
//                        if (bitmap == null)
//                            return false;

//                        // Convert to ESC/POS
//                        byte[] escPos = PrinterHelper.ConvertImageToEscPos_80(bitmap, 80, false);

//                        // Gửi qua serial
//                        port.Write(escPos, 0, escPos.Length);
//                        port.Write(new byte[] { 0x0A }, 0, 1);  // LF
//                    }

//                    // Cắt giấy
//                    port.Write(new byte[] { 0x1D, 0x56, 0x00 }, 0, 3);

//                    // Mở ngăn tiền
//                    if (isOpenCashDrawer)
//                    {
//                        port.Write(new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA }, 0, 5);
//                    }

//                    port.Close();
//                    return true;
//                }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"❌ Lỗi Serial: {ex.Message}");
//                return false;
//            }
//        }
//        #endregion

//        #region TCP/IP Internal (Nếu POS có server nội bộ)
//        /// <summary>
//        /// Ví dụ: Kết nối qua TCP/IP nội bộ
//        /// </summary>
//        public static bool SendViaInternalTCP(string ipAddress, int port, List<string> imageUrls, bool isOpenCashDrawer = false)
//        {
//            Console.WriteLine($"⚠️ TCP/IP internal POS chưa triển khai");
//            Console.WriteLine($"   IP: {ipAddress}:{port}");
//            // Tương tự LAN connection, nhưng port khác
//            return false;
//        }
//        #endregion

//        #region API (Nếu POS có API REST/HTTP)
//        /// <summary>
//        /// Ví dụ: Kết nối qua API HTTP
//        /// </summary>
//        public static async Task<bool> SendViaAPIAsync(string apiUrl, List<string> imageUrls, bool isOpenCashDrawer = false)
//        {
//            Console.WriteLine($"⚠️ API POS chưa triển khai");
//            Console.WriteLine($"   API: {apiUrl}");
//            // POST request tới API endpoint
//            return false;
//        }
//        #endregion

//        /// <summary>
//        /// Liệt kê các COM port có sẵn
//        /// </summary>
//        public static List<string> GetAvailableSerialPorts()
//        {
//            return SerialPort.GetPortNames().ToList();
//        }
//    }
//}
