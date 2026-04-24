using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using LibUsbDotNet;
using LibUsbDotNet.Main;
using System.Windows;
using System.Drawing.Imaging;
using printer.Models;
using InTheHand.Net.Sockets;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using static printer.Utilities.PrinterHelper;
using MonaPrinterHub.Models;

namespace printer.Utilities
{
    public class PrinterHelper
    {
        #region In USB
        /// <summary>
        /// Gửi lệnh in đến máy in USB
        /// Hỗ trợ 2 cách kết nối:
        /// 1. Dùng driver sẵn có: is_direct_driver = true (Windows Printer)
        /// 2. Dùng USB trực tiếp: VID + PID (LibUsbDotNet)
        /// </summary>
        public static bool SendToPrinterUSB(PrinterDevice printer, List<string> printLines, List<string> zplDatas, bool isAllowOpenCash)
        {
            var isOpenCash = false;
            // Nếu máy in được phép mở két và lệnh in gửi xuống yêu cầu mở phải mở két thì mới được mở
            if (printer.is_open_cash_drawer == true && isAllowOpenCash == true)
                isOpenCash = true;

            // === Cách 1: Dùng driver sẵn có (Windows Printer) ===
            if (printer.is_direct_driver == true || (printer.printer_vid ?? 0) == 0 || (printer.printer_pid ?? 0) == 0)
            {
                if (string.IsNullOrEmpty(printer.printer_name))
                {
                    Console.WriteLine("❌ Lỗi: printer_name không được để trống khi dùng direct driver");
                    return false;
                }
                Console.WriteLine($"🖨️ In qua driver sẵn có: {printer.printer_name}");
                return Usb_Driver_Command(
                    printer.printer_name,
                    printLines,
                    printer.paper_size_width ?? 80,
                    isOpenCash,
                    printer.is_color_inversion ?? false
                );
            }

            // === Cách 2: Dùng USB trực tiếp (LibUsbDotNet) ===
            Console.WriteLine($"🔌 In qua USB trực tiếp (VID: {printer.printer_vid:X4}, PID: {printer.printer_pid:X4})");
            
            // Máy in sài lệnh ZPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.ZPL)
            {
                return Usb_ZPL_Command(
                    printer.printer_vid ?? 0,
                    printer.printer_pid ?? 0,
                    printLines,
                    zplDatas,
                    isOpenCash,
                    printer.printer_instance_id
                );
            }
            
            // Máy in sài lệnh TSPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.TSPL)
            {
                return Usb_TSPL_Command(
                    printer.printer_vid ?? 0,
                    printer.printer_pid ?? 0,
                    printLines,
                    printer.paper_size_width ?? 80,
                    isOpenCash,
                    printer.printer_instance_id
                );
            }
            
            var isUseGSv0 = false;
            // Máy in sài lệnh GSv0
            if (printer.printer_mode == (int)CoreContant.printer_mode.EscGSv0)
            {
                isUseGSv0 = true;
            }
            
            // Máy in sài lệnh ESC/POS (mặc định)
            return Usb_EscPos_Command(
                printer.printer_vid ?? 0,
                printer.printer_pid ?? 0,
                printLines,
                printer.paper_size_width ?? 80,
                printer.is_color_inversion ?? false,
                isOpenCash,
                printer.printer_instance_id,
                isUseGSv0
            );
        }

        #region Máy in sài lệnh ESC/POS 
        //ghi chú isUseGSv0 áp dụng cho 1 số dòng máy đời cũ k sài được lệnh in ESC *
        public static bool Usb_EscPos_Command(
            int vId,
            int pId,
            List<string> printLines,
            int widthPaper,
            bool is_color_inversion,
            bool is_open_cash_drawer,
            string instanceId,
            bool isUseGSv0 = false)
        {
            UsbDevice printerDevice = null;
            IUsbDevice wholeDevice = null;

            try
            {
                UsbDeviceFinder usbFinder = new UsbDeviceFinder(vId, pId, instanceId);
                printerDevice = UsbDevice.OpenUsbDevice(usbFinder);

                if (printerDevice == null)
                {
                    Console.WriteLine("❌ Không tìm thấy máy in USB.");
                    return false;
                }

                wholeDevice = printerDevice as IUsbDevice;
                if (wholeDevice != null)
                {
                    wholeDevice.SetConfiguration(1);
                    wholeDevice.ClaimInterface(0);
                }

                // ===============================
                // 1️ MỞ ENDPOINT (1 LẦN)
                // ===============================
                UsbEndpointWriter writer = printerDevice.OpenEndpointWriter(WriteEndpointID.Ep01);

                // ===============================
                // 2️ RESET + CLEAR STATE (1 LẦN)
                // ===============================
                writer.Write(new byte[] { 0x1B, 0x40 }, 3000, out _);       // ESC @
                writer.Write(new byte[] { 0x1D, 0x42, 0x00 }, 3000, out _); // GS B 0

                // 🔊 BEEP báo có đơn
                //writer.Write(new byte[] { 0x07 }, 1000, out _);
                //Thread.Sleep(50);

                // 🔊 Buzzer ESC ( A
                writer.Write(new byte[] { 0x1B, 0x28, 0x41, 0x04, 0x00, 0x30, 0x01, 0x01, 0x01 }, 1000, out _);
                Thread.Sleep(100);

                // ===============================
                // 3️ IN NỘI DUNG TEXT
                // ===============================
                if (printLines == null || printLines.Count == 0)
                {
                    Console.WriteLine("❌ printLines không có dữ liệu để in");
                    return false;
                }

                // Gửi các dòng text
                foreach (string line in printLines)
                {

                    // Gửi dòng text + line feed
                    byte[] lineData = Encoding.UTF8.GetBytes(line + "\n");
                    writer.Write(lineData, 3000, out _);
                    Thread.Sleep(50);
                }

                // ===============================
                // 4️ CẮT GIẤY (SAU CÙNG)
                // ===============================
                writer.Write(new byte[] { 0x1D, 0x56, 0x00 }, 3000, out _); // Full cut

                // ===============================
                // 5️ MỞ KÉT (NẾU CÓ)
                // ===============================
                if (is_open_cash_drawer)
                {
                    writer.Write(new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA }, 3000, out _);
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi in USB: {ex}");
                return false;
            }
            finally
            {
                if (wholeDevice != null)
                {
                    try { wholeDevice.ReleaseInterface(0); } catch { }
                }

                if (printerDevice != null)
                {
                    printerDevice.Close();
                }

                UsbDevice.Exit();
            }
        }


        //public static bool Usb_EscPos_Command(int vId, int pId, List<string> imageUrls, int widthPaper, bool is_color_inversion, bool is_open_cash_drawer, string instanceId, bool isUseGSv0 = false)
        //{
        //    UsbDevice printerDevice = null;
        //    IUsbDevice wholeDevice = null;

        //    try
        //    {
        //        UsbDeviceFinder usbFinder = new UsbDeviceFinder(vId, pId, instanceId);
        //        printerDevice = UsbDevice.OpenUsbDevice(usbFinder);

        //        if (printerDevice == null)
        //        {
        //            Console.WriteLine("❌ Không tìm thấy máy in USB.");
        //            return false;
        //        }

        //        Console.WriteLine("✅ Đã kết nối máy in qua USB.");

        //        wholeDevice = printerDevice as IUsbDevice;
        //        if (wholeDevice != null)
        //        {
        //            wholeDevice.SetConfiguration(1);
        //            wholeDevice.ClaimInterface(0);
        //        }

        //        // Tổng hợp tất cả ESC/POS commands của ảnh
        //        List<byte> fullCommand = new List<byte>();

        //        foreach (string imageUrl in imageUrls)
        //        {
        //            Bitmap bitmap = DownloadImage(imageUrl);
        //            if (bitmap == null)
        //            {
        //                Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                return false;
        //            }
        //            byte[] escPosCommand = null;
        //            if(isUseGSv0 == true)
        //            {
        //                escPosCommand = ConvertImageToEscPos_GSv0_1Bpp(bitmap);
        //            }
        //            else
        //            {
        //                if (widthPaper == 58 || widthPaper == 50)
        //                {
        //                    escPosCommand = ConvertImageToEscPos_58(bitmap, is_color_inversion);

        //                }
        //                else
        //                {
        //                    escPosCommand = ConvertImageToEscPos_80(bitmap, widthPaper, is_color_inversion);
        //                }
        //            }                  
        //            fullCommand.AddRange(escPosCommand);

        //            // Thêm lệnh xuống dòng hoặc cắt giấy nếu cần
        //            fullCommand.AddRange(new byte[] { 0x0A }); // new line
        //            if (is_open_cash_drawer)
        //            {
        //                fullCommand.AddRange(new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA });
        //            }
        //        }

        //        byte[] finalData = fullCommand.ToArray();


        //        // Gửi dữ liệu qua các endpoint thử nghiệm
        //        bool success = false;
        //        int[] endpointsToTry = { (int)WriteEndpointID.Ep01, (int)WriteEndpointID.Ep02, (int)WriteEndpointID.Ep03 };

        //        //MessageBox.Show("Tới vòng for rồi", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        foreach (int endpoint in endpointsToTry)
        //        {
        //            try
        //            {
        //                UsbEndpointWriter writer = printerDevice.OpenEndpointWriter((WriteEndpointID)endpoint);
        //                writer.Write(finalData, 10000, out int bytesWritten);

        //                Console.WriteLine($"✅ Gửi dữ liệu đến endpoint {endpoint}, số byte: {bytesWritten}");
        //                success = true;
        //            }
        //            catch (Exception ex)
        //            {
        //                //MessageBox.Show($"❌ Lỗi tại endpoint {endpoint}: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //                Console.WriteLine($"❌ Lỗi tại endpoint {endpoint}: {ex.Message}");
        //            }
        //        }

        //        return success;
        //    }
        //    catch (Exception ex)
        //    {
        //        //MessageBox.Show($"❌ Lỗi khi in ảnh: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        Console.WriteLine($"❌ Lỗi khi in ảnh: {ex.Message}");
        //        return false;
        //    }
        //    finally
        //    {
        //        if (wholeDevice != null)
        //        {
        //            try { wholeDevice.ReleaseInterface(0); } catch (Exception ex) { Console.WriteLine($"Lỗi giải phóng giao diện: {ex.Message}"); }
        //        }
        //        if (printerDevice != null)
        //        {
        //            printerDevice.Close();
        //        }
        //        UsbDevice.Exit();
        //    }
        //}
        #endregion

        #region Máy in sài lệnh TSPL
        public static bool Usb_TSPL_Command(int vId, int pId, List<string> printLines, int widthMm, bool is_open_cash_drawer, string instanceId)
        {
            UsbDevice printerDevice = null;
            IUsbDevice wholeDevice = null;

            try
            {
                if (widthMm <= 58)
                    widthMm -= 5;

                UsbDeviceFinder usbFinder = new UsbDeviceFinder(vId, pId, instanceId);
                printerDevice = UsbDevice.OpenUsbDevice(usbFinder);

                if (printerDevice == null)
                {
                    Console.WriteLine("❌ Không tìm thấy máy in USB TSPL.");
                    return false;
                }

                Console.WriteLine("✅ Đã kết nối máy in TSPL qua USB.");

                wholeDevice = printerDevice as IUsbDevice;
                if (wholeDevice != null)
                {
                    wholeDevice.SetConfiguration(1);
                    wholeDevice.ClaimInterface(0);
                }

                // Lệnh mở két kiểu ESC/POS
                byte[] openDrawerCmd = new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA };

                // Xây dựng TSPL command từ text lines
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"SIZE {widthMm} mm,100 mm");
                sb.AppendLine("GAP 3 mm,0");
                sb.AppendLine("CLS");
                sb.AppendLine("DIRECTION 0,0");
                
                // Thêm các dòng text từ printLines
                int yPos = 10;
                foreach (string line in printLines)
                {
                    sb.AppendLine($"TEXT 10,{yPos},\"0\",0,1,1,\"{line}\"");
                    yPos += 20;
                }
                
                sb.AppendLine("PRINT 1");
                sb.AppendLine("CUT");
                
                byte[] tsplCmd = Encoding.ASCII.GetBytes(sb.ToString());

                int[] endpoints = { (int)WriteEndpointID.Ep01, (int)WriteEndpointID.Ep02 };
                bool success = false;

                foreach (int ep in endpoints)
                {
                    try
                    {
                        UsbEndpointWriter writer = printerDevice.OpenEndpointWriter((WriteEndpointID)ep);

                        // Gửi lệnh in TSPL
                        writer.Write(tsplCmd, 10000, out int bytesWritten);
                        Console.WriteLine($"✅ Gửi TSPL text đến endpoint {ep}, {bytesWritten} byte.");

                        // Gửi lệnh mở két (nếu cần)
                        if (is_open_cash_drawer)
                        {
                            writer.Write(openDrawerCmd, 10000, out int cdBytes);
                            Console.WriteLine($"✅ Gửi lệnh mở két tại endpoint {ep}, {cdBytes} byte.");
                        }

                        success = true;
                        break; // gửi thành công 1 endpoint là đủ
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Lỗi endpoint {ep}: {ex.Message}");
                    }
                }

                if (!success) return false;

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi in TSPL: {ex.Message}");
                return false;
            }
            finally
            {
                if (wholeDevice != null)
                {
                    try { wholeDevice.ReleaseInterface(0); } catch { }
                }
                if (printerDevice != null)
                {
                    printerDevice.Close();
                }
                UsbDevice.Exit();
            }
        }
        //public static bool Usb_TSPL_Command(int vId, int pId, List<string> imageUrls, int widthMm, string instanceId)
        //{
        //    UsbDevice printerDevice = null;
        //    IUsbDevice wholeDevice = null;

        //    try
        //    {
        //        if (widthMm <= 58)
        //            widthMm -= 5;

        //        UsbDeviceFinder usbFinder = new UsbDeviceFinder(vId, pId, instanceId);
        //        printerDevice = UsbDevice.OpenUsbDevice(usbFinder);

        //        if (printerDevice == null)
        //        {
        //            Console.WriteLine("❌ Không tìm thấy máy in USB TSPL.");
        //            return false;
        //        }

        //        Console.WriteLine("✅ Đã kết nối máy in TSPL qua USB.");

        //        wholeDevice = printerDevice as IUsbDevice;
        //        if (wholeDevice != null)
        //        {
        //            wholeDevice.SetConfiguration(1);
        //            wholeDevice.ClaimInterface(0);
        //        }

        //        foreach (string imageUrl in imageUrls)
        //        {
        //            Bitmap bitmap = DownloadImage(imageUrl);
        //            if (bitmap == null)
        //            {
        //                Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                return false;
        //            }

        //            // Chuyển sang 1-bit và tạo lệnh TSPL
        //            //Bitmap monoBmp = ConvertTo1Bpp(bitmap);
        //            byte[] bmpData = GetTSPLBitmapBytes(bitmap);
        //            int widthBytes = bitmap.Width / 8;
        //            int height = bitmap.Height;

        //            StringBuilder sb = new StringBuilder();
        //            // Giả sử độ phân giải ảnh là 203 DPI (chuẩn của máy in nhiệt)
        //            const double DPI = 203.0;

        //            // Tính chiều cao mm = pixel / DPI * 25.4
        //            double heightMmFromPixel = bitmap.Height / DPI * 25.4;
        //            int heightMmActual = (int)Math.Ceiling(heightMmFromPixel);

        //            sb.AppendLine($"SIZE {widthMm} mm,{heightMmActual} mm");
        //            sb.AppendLine("GAP 3 mm,0");
        //            sb.AppendLine("CLS");
        //            sb.AppendLine($"BITMAP 0,0,{widthBytes},{height},0,");
        //            byte[] header = Encoding.ASCII.GetBytes(sb.ToString());
        //            byte[] printCmd = Encoding.ASCII.GetBytes("\nPRINT 1\nCUT\n");

        //            byte[] finalData = new byte[header.Length + bmpData.Length + printCmd.Length];
        //            Buffer.BlockCopy(header, 0, finalData, 0, header.Length);
        //            Buffer.BlockCopy(bmpData, 0, finalData, header.Length, bmpData.Length);
        //            Buffer.BlockCopy(printCmd, 0, finalData, header.Length + bmpData.Length, printCmd.Length);

        //            // Gửi đến endpoint
        //            int[] endpoints = { (int)WriteEndpointID.Ep01, (int)WriteEndpointID.Ep02 };
        //            bool success = false;

        //            foreach (int ep in endpoints)
        //            {
        //                try
        //                {
        //                    UsbEndpointWriter writer = printerDevice.OpenEndpointWriter((WriteEndpointID)ep);
        //                    writer.Write(finalData, 10000, out int bytesWritten);
        //                    Console.WriteLine($"✅ Gửi TSPL ảnh đến endpoint {ep}, {bytesWritten} byte.");
        //                    success = true;
        //                }
        //                catch (Exception ex)
        //                {
        //                    Console.WriteLine($"❌ Lỗi endpoint {ep}: {ex.Message}");
        //                }
        //            }

        //            if (!success) return false;
        //        }

        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Lỗi khi in TSPL: {ex.Message}");
        //        return false;
        //    }
        //    finally
        //    {
        //        if (wholeDevice != null)
        //        {
        //            try { wholeDevice.ReleaseInterface(0); } catch { }
        //        }
        //        if (printerDevice != null)
        //        {
        //            printerDevice.Close();
        //        }
        //        UsbDevice.Exit();
        //    }
        //}
        #endregion       

        #region Máy in sài lệnh ZPL
        public static bool Usb_ZPL_Command(int vId, int pId, List<string> printLines, List<string> zplDatas, bool is_open_cash_drawer, string instanceId)
        {

            StringBuilder allZpl = new StringBuilder();

            if (zplDatas != null && zplDatas.Count > 0)
            {
                foreach (var zpl in zplDatas)
                {
                    allZpl.AppendLine(zpl);
                }
            }

            // ZPL dưới dạng byte ASCII
            byte[] zplData = Encoding.ASCII.GetBytes(allZpl.ToString());

            // Tạo list byte để dễ append thêm command khác
            List<byte> fullCommand = new List<byte>();
            fullCommand.AddRange(zplData);

            // Nếu muốn mở két thì thêm ESC p
            if (is_open_cash_drawer)
            {
                // ESC p m t1 t2
                // 0x1B 0x70 0x00 0x19 0xFA
                fullCommand.AddRange(new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA });
            }

            byte[] sendData = fullCommand.ToArray();

            // Kết nối USB
            UsbDeviceFinder finder = new UsbDeviceFinder(vId, pId, instanceId);
            UsbDevice device = UsbDevice.OpenUsbDevice(finder);
            if (device == null)
            {
                return false;
            }

            IUsbDevice wholeUsb = device as IUsbDevice;
            if (wholeUsb != null)
            {
                wholeUsb.SetConfiguration(1);
                wholeUsb.ClaimInterface(0);
            }

            try
            {
                bool success = false;
                for (int ep = 1; ep <= 3; ep++)
                {
                    WriteEndpointID endpoint = (WriteEndpointID)Enum.Parse(
                        typeof(WriteEndpointID),
                        $"Ep0{ep}"
                    );
                    UsbEndpointWriter writer = device.OpenEndpointWriter(endpoint);

                    Console.WriteLine($"📤 Đang gửi lệnh tới endpoint: {endpoint}");
                    ErrorCode ec = writer.Write(sendData, 10000, out int bytesWritten);

                    if (ec == ErrorCode.None && bytesWritten > 0)
                    {
                        Console.WriteLine($"✅ Gửi thành công tại {endpoint}, {bytesWritten} byte.");
                        success = true;
                        // Nếu đã gửi ok 1 endpoint thì có thể break luôn
                        break;
                    }
                    else
                    {
                        Console.WriteLine($"⚠️ Lỗi tại {endpoint}: {ec}");
                    }
                }

                return success;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi giao tiếp với máy in: {ex.Message}");
                return false;
            }
            finally
            {
                device.Close();
                UsbDevice.Exit();
            }
        }
        //public static bool Usb_ZPL_Command(int vId, int pId, List<string> imageUrls, List<string> zplDatas, string instanceId, bool is_open_cash_drawer)
        //{
        //    if (imageUrls == null || imageUrls.Count == 0)
        //    {
        //        return false;
        //    }

        //    StringBuilder allZpl = new StringBuilder();

        //    if(zplDatas != null && zplDatas.Count > 0)
        //    {
        //        foreach (var zpl in zplDatas)
        //        {
        //            allZpl.AppendLine(zpl);
        //        }
        //    }        

        //    byte[] zplData = Encoding.ASCII.GetBytes(allZpl.ToString());

        //    // Kết nối USB
        //    UsbDeviceFinder finder = new UsbDeviceFinder(vId, pId, instanceId);
        //    UsbDevice device = UsbDevice.OpenUsbDevice(finder);
        //    if (device == null)
        //    {
        //        return false;
        //    }

        //    IUsbDevice wholeUsb = device as IUsbDevice;
        //    if (wholeUsb != null)
        //    {
        //        wholeUsb.SetConfiguration(1);
        //        wholeUsb.ClaimInterface(0);
        //    }

        //    try
        //    {
        //        bool success = false;
        //        for (int ep = 1; ep <= 3; ep++)
        //        {
        //            WriteEndpointID endpoint = (WriteEndpointID)Enum.Parse(typeof(WriteEndpointID), $"Ep0{ep}");
        //            UsbEndpointWriter writer = device.OpenEndpointWriter(endpoint);

        //            Console.WriteLine($"📤 Đang gửi lệnh in tới endpoint: {endpoint}");
        //            ErrorCode ec = writer.Write(zplData, 10000, out int bytesWritten);

        //            if (ec == ErrorCode.None && bytesWritten > 0)
        //            {
        //                Console.WriteLine($"✅ Gửi thành công tại {endpoint}, {bytesWritten} byte.");
        //                success = true;
        //            }
        //            else
        //            {
        //                Console.WriteLine($"⚠️ Lỗi tại {endpoint}: {ec}");
        //            }
        //        }

        //        return success;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Lỗi khi giao tiếp với máy in: {ex.Message}");
        //        return false;
        //    }
        //    finally
        //    {
        //        device.Close();
        //        UsbDevice.Exit();
        //    }
        //}         
        #endregion

        #region Máy in có driver riêng

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true)]
        private static extern bool OpenPrinter(string pprinter_name, out IntPtr phPrinter, IntPtr pDefault);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter")]
        private static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA")]
        private static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In] ref DOC_INFO_1 pDocInfo);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter")]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter")]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter")]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter")]
        private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        [DllImport("winspool.Drv", SetLastError = true)]
        static extern bool GetJob(IntPtr hPrinter, int JobId, int Level, IntPtr pJob, int cbBuf, out int pcbNeeded);

        [DllImport("winspool.Drv", SetLastError = true)]
        static extern bool SetJob(IntPtr hPrinter, int JobId, int Level, IntPtr pJob, int Command);

        [DllImport("winspool.drv", SetLastError = true, CharSet = CharSet.Auto)]
        static extern bool EnumJobs(IntPtr hPrinter, int FirstJob, int NoJobs, int Level, IntPtr pJob, int cbBuf, out int pcbNeeded, out int pcReturned);


        private const int JOB_CONTROL_DELETE = 5;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct JOB_INFO_2
        {
            public int JobId;
            [MarshalAs(UnmanagedType.LPTStr)] public string pprinter_name;
            [MarshalAs(UnmanagedType.LPTStr)] public string pMachineName;
            [MarshalAs(UnmanagedType.LPTStr)] public string pUserName;
            [MarshalAs(UnmanagedType.LPTStr)] public string pDocument;
            [MarshalAs(UnmanagedType.LPTStr)] public string pDatatype;
            [MarshalAs(UnmanagedType.LPTStr)] public string pStatus;
            public int Status;
            public int Priority;
            public int Position;
            public int TotalPages;
            public int PagesPrinted;
            public System.Runtime.InteropServices.ComTypes.FILETIME Submitted;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DOC_INFO_1
        {
            [MarshalAs(UnmanagedType.LPStr)]
            public string pDocName;

            [MarshalAs(UnmanagedType.LPStr)]
            public string pOutputFile;

            [MarshalAs(UnmanagedType.LPStr)]
            public string pDataType;

        }
        private static int GetLastJobId(string printer_name)
        {
            if (!OpenPrinter(printer_name, out IntPtr hPrinter, IntPtr.Zero))
                return -1;

            try
            {
                int bytesNeeded = 0, jobsReturned = 0;
                EnumJobs(hPrinter, 0, 100, 1, IntPtr.Zero, 0, out bytesNeeded, out jobsReturned);

                if (bytesNeeded == 0 || jobsReturned == 0)
                    return -1;

                IntPtr pJobInfo = Marshal.AllocHGlobal(bytesNeeded);
                try
                {
                    if (!EnumJobs(hPrinter, 0, 100, 1, pJobInfo, bytesNeeded, out bytesNeeded, out jobsReturned))
                        return -1;

                    int jobSize = Marshal.SizeOf(typeof(JOB_INFO_2));
                    int lastJobId = -1;

                    for (int i = 0; i < jobsReturned; i++)
                    {
                        IntPtr pJob = new IntPtr(pJobInfo.ToInt64() + i * jobSize);
                        JOB_INFO_2 job = Marshal.PtrToStructure<JOB_INFO_2>(pJob);

                        if (job.JobId > lastJobId)
                            lastJobId = job.JobId;
                    }

                    return lastJobId;
                }
                finally
                {
                    Marshal.FreeHGlobal(pJobInfo);
                }
            }
            finally
            {
                ClosePrinter(hPrinter);
            }
        }

        public static bool Usb_Driver_Command(string printer_name, List<string> printLines, int widthPaper, bool is_open_cash_drawer, bool is_color_inversion)
        {
            printer_name = printer_name.Split(':')[0];
            IntPtr pPrinter;
            DOC_INFO_1 docInfo = new DOC_INFO_1
            {
                pDocName = "Raw ESC/POS Doc",
                pDataType = "RAW"
            };

            if (!OpenPrinter(printer_name, out pPrinter, IntPtr.Zero)) return false;
            if (!StartDocPrinter(pPrinter, 1, ref docInfo))
            {
                ClosePrinter(pPrinter);
                return false;
            }

            List<byte> fullCommand = new List<byte>();

            // Thêm các lệnh khởi tạo ESC/POS
            fullCommand.AddRange(new byte[] { 0x1B, 0x40 }); // ESC @
            
            // Gửi các dòng text từ printLines
            foreach (string line in printLines)
            {
                byte[] lineData = Encoding.UTF8.GetBytes(line + "\n");
                fullCommand.AddRange(lineData);
            }

            // Cắt giấy
            fullCommand.AddRange(new byte[] { 0x1D, 0x56, 0x00 }); // Full cut

            // Mở két (nếu cần)
            if (is_open_cash_drawer)
            {
                byte[] openDrawerCmd = new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA };
                fullCommand.AddRange(openDrawerCmd);
            }

            byte[] finalData = fullCommand.ToArray();

            int jobId = GetLastJobId(printer_name);

            var cts = new CancellationTokenSource();
            Task timeoutTask = Task.Run(async () =>
            {
                await Task.Delay(10000); // 10 giây
                if (!cts.IsCancellationRequested)
                {
                    SetJob(pPrinter, jobId, 0, IntPtr.Zero, JOB_CONTROL_DELETE);
                }
            });

            bool success = StartPagePrinter(pPrinter);
            if (success)
            {
                // nên pin mảng hoặc dùng fixed, nhưng tạm giữ nguyên kiểu bạn đang dùng
                WritePrinter(
                    pPrinter,
                    Marshal.UnsafeAddrOfPinnedArrayElement(finalData, 0),
                    finalData.Length,
                    out _
                );
                EndPagePrinter(pPrinter);
            }

            EndDocPrinter(pPrinter);
            ClosePrinter(pPrinter);
            cts.Cancel();
            return success;
        }

        //public static bool Usb_Driver_Command(string printer_name, List<string> imageUrls, int widthPaper, bool is_color_inversion)
        //{
        //    printer_name = printer_name.Split(':')[0];
        //    IntPtr pPrinter;
        //    DOC_INFO_1 docInfo = new DOC_INFO_1
        //    {
        //        pDocName = "Raw ESC/POS Doc",
        //        pDataType = "RAW"
        //    };

        //    if (!OpenPrinter(printer_name, out pPrinter, IntPtr.Zero)) return false;
        //    if (!StartDocPrinter(pPrinter, 1, ref docInfo))
        //    {
        //        ClosePrinter(pPrinter);
        //        return false;
        //    }

        //    List<byte> fullCommand = new List<byte>();

        //    foreach (string imageUrl in imageUrls)
        //    {
        //        Bitmap bitmap = DownloadImage(imageUrl);
        //        if (bitmap == null)
        //        {
        //            //MessageBox.Show("❌ Không thể tải ảnh từ URL: {imageUrl}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //            Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //            return false;
        //        }
        //        byte[] escPosCommand = null;
        //        if (widthPaper == 58)
        //        {
        //            escPosCommand = ConvertImageToEscPos_58(bitmap, is_color_inversion);

        //        }
        //        else
        //        {
        //            escPosCommand = ConvertImageToEscPos_80(bitmap, widthPaper, is_color_inversion);
        //        }
        //        fullCommand.AddRange(escPosCommand);

        //        // Thêm lệnh xuống dòng hoặc cắt giấy nếu cần
        //        fullCommand.AddRange(new byte[] { 0x0A }); // new line

        //        fullCommand.AddRange(new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA });
        //    }

        //    byte[] finalData = fullCommand.ToArray();

        //    int jobId = GetLastJobId(printer_name);

        //    var cts = new CancellationTokenSource();
        //    Task timeoutTask = Task.Run(async () =>
        //    {
        //        await Task.Delay(10000); // 10 giây
        //        if (!cts.IsCancellationRequested)
        //        {
        //            SetJob(pPrinter, jobId, 0, IntPtr.Zero, JOB_CONTROL_DELETE);
        //        }
        //    });

        //    bool success = StartPagePrinter(pPrinter);
        //    if (success)
        //    {
        //        WritePrinter(pPrinter, Marshal.UnsafeAddrOfPinnedArrayElement(finalData, 0), finalData.Length, out _);
        //        EndPagePrinter(pPrinter);
        //    }

        //    EndDocPrinter(pPrinter);
        //    ClosePrinter(pPrinter);
        //    cts.Cancel();
        //    return success;
        //}

        #endregion

        #endregion

        #region In LAN
        /// <summary>
        /// Gửi lệnh in đến máy in kết nối LAN
        /// </summary>
        public static bool SendToPrinterLAN(PrinterDevice printer, List<string> printLines, List<string> zplDatas, bool isAllowOpenCash)
        {
            var isOpenCash = false;
            // Nếu máy in được phép mở két và lệnh in gửi xuống yêu cầu mở phải mở két thì mới được mở
            if (printer.is_open_cash_drawer == true && isAllowOpenCash == true)
                isOpenCash = true;

            if (string.IsNullOrEmpty(printer.printer_name))
            {
                Console.WriteLine("❌ Lỗi: printer_ip không được để trống cho kết nối LAN");
                return false;
            }

            var port = printer.lan_port ?? 9100;

            // Máy in sài lệnh ZPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.ZPL)
            {
                return Lan_ZPL_Command(printer.printer_name, printLines, zplDatas, isOpenCash, port);
            }
            
            // Máy in sài lệnh TSPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.TSPL)
            {
                return Lan_TSPL_Command(printer.printer_name, printLines, printer.paper_size_width ?? 80, isOpenCash, port);
            }
            
            var isUseGSv0 = false;
            // Máy in sài lệnh GSv0
            if (printer.printer_mode == (int)CoreContant.printer_mode.EscGSv0)
            {
                isUseGSv0 = true;
            }
            
            // Máy in sài lệnh ESC/POS (mặc định)
            return Lan_EscPos_Command(
                printer.printer_name,
                printLines,
                printer.paper_size_width ?? 80,
                printer.is_color_inversion ?? false,
                printer.is_open_cash_drawer ?? false,
                port,
                isUseGSv0
            );
        }

        #region Máy in sài lệnh ESC/POS
        public static bool Lan_EscPos_Command(
            string printerIp,
            List<string> printLines,
            int widthPaper,
            bool is_color_inversion,
            bool is_open_cash_drawer,
            int port = 9100,
            bool isUseGSv0 = false)
        {
            try
            {
                using (TcpClient client = new TcpClient(printerIp, port))
                using (NetworkStream stream = client.GetStream())
                {
                    // ===============================
                    // 1️ RESET + CLEAR STATE (1 LẦN)
                    // ===============================
                    byte[] reset = { 0x1B, 0x40 };           // ESC @
                    byte[] disableInvert = { 0x1D, 0x42, 0x00 }; // GS B 0

                    stream.Write(reset, 0, reset.Length);
                    stream.Write(disableInvert, 0, disableInvert.Length);

                    // (tuỳ chọn) căn trái cho chắc
                    stream.Write(new byte[] { 0x1B, 0x61, 0x00 }, 0, 3);

                    // ===============================
                    // 2️ IN NỘI DUNG TEXT
                    // ===============================
                    if (printLines == null || printLines.Count == 0)
                    {
                        Console.WriteLine("❌ printLines không có dữ liệu để in");
                        return false;
                    }

                    // Gửi các dòng text
                    foreach (string line in printLines)
                    {
                        byte[] lineData = Encoding.UTF8.GetBytes(line + "\n");
                        stream.Write(lineData, 0, lineData.Length);
                        Thread.Sleep(20);
                    }

                    // ===============================
                    // 3️ CẮT GIẤY (SAU CÙNG)
                    // ===============================
                    byte[] cut = { 0x1D, 0x56, 0x00 }; // Full cut
                    stream.Write(cut, 0, cut.Length);

                    // ===============================
                    // 4️ MỞ KÉT (NẾU CÓ)
                    // ===============================
                    if (is_open_cash_drawer)
                    {
                        byte[] openCash = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
                        stream.Write(openCash, 0, openCash.Length);
                    }

                    stream.Flush();
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi in LAN: {ex}");
                return false;
            }
        }

        //public static bool Lan_EscPos_Command(string printerIp, List<string> imageUrls, int widthPaper, bool is_color_inversion, bool is_open_cash_drawer, int port = 9100, bool isUseGSv0 = false)
        //{
        //    using (TcpClient client = new TcpClient(printerIp, port))
        //    using (NetworkStream stream = client.GetStream())
        //    {
        //        foreach (string imageUrl in imageUrls)
        //        {
        //            Bitmap bitmap = DownloadImage(imageUrl);
        //            if (bitmap == null)
        //            {
        //                Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                return false;
        //            }

        //            byte[] escPosCommand = null;
        //            if (isUseGSv0 == true)
        //            {
        //                escPosCommand = ConvertImageToEscPos_GSv0_1Bpp(bitmap);
        //            }
        //            else
        //            {
        //                if (widthPaper == 58 || widthPaper == 50)
        //                {
        //                    escPosCommand = ConvertImageToEscPos_58(bitmap, is_color_inversion);

        //                }
        //                else
        //                {
        //                    escPosCommand = ConvertImageToEscPos_80(bitmap, widthPaper, is_color_inversion);
        //                }
        //            }

        //            // 🟢 Căn giữa (ESC a 1)
        //            byte[] alignCenter = { 0x1B, 0x61, 0x01 };
        //            stream.Write(alignCenter, 0, alignCenter.Length);

        //            // 🖨️ Gửi lệnh in ảnh
        //            stream.Write(escPosCommand, 0, escPosCommand.Length);

        //            // ➕ Dòng mới
        //            byte[] newLine = { 0x0A };
        //            stream.Write(newLine, 0, newLine.Length);

        //            // 🟢 (Tùy chọn) Lệnh cắt giấy sau mỗi ảnh
        //            byte[] cut = { 0x1D, 0x56, 0x00 }; // full cut
        //            stream.Write(cut, 0, cut.Length);
        //            if (is_open_cash_drawer)
        //            {
        //                byte[] openCash = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
        //                stream.Write(openCash, 0,openCash.Length);
        //            }
        //        }

        //        return true;
        //    }
        //}     
        #endregion       

        #region Máy in sài lệnh ZPL      
        public static bool Lan_ZPL_Command(string printerIp, List<string> printLines, List<string> zplDatas, bool is_open_cash_drawer, int port = 9100)
        {
            try
            {
                using (TcpClient client = new TcpClient(printerIp, port))
                using (NetworkStream stream = client.GetStream())
                {
                    // Nếu muốn in từ imageUrls thì bật lại khối này, tạm bỏ qua như code của bạn

                    if (zplDatas != null && zplDatas.Count > 0)
                    {
                        foreach (var zplCommand in zplDatas)
                        {
                            if (string.IsNullOrWhiteSpace(zplCommand))
                                continue;

                            byte[] zplData = Encoding.ASCII.GetBytes(zplCommand);

                            stream.Write(zplData, 0, zplData.Length);
                            stream.Flush();

                            Console.WriteLine("✅ Đã gửi ZPL thành công.");
                        }
                    }

                    // 👉 Sau khi in xong, nếu cần thì mở két
                    if (is_open_cash_drawer)
                    {
                        // ESC p m t1 t2
                        byte[] openDrawerCmd = new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA };

                        stream.Write(openDrawerCmd, 0, openDrawerCmd.Length);
                        stream.Flush();

                        Console.WriteLine("💰 Đã gửi lệnh mở két qua LAN (ZPL).");
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi Lan_ZPL_Command: {ex.Message}");
                return false;
            }
        }
        //public static bool Lan_ZPL_Command(string printerIp, List<string> imageUrls, List<string> zplDatas, int port = 9100)
        //{
        //    using (TcpClient client = new TcpClient(printerIp, port))
        //    using (NetworkStream stream = client.GetStream())
        //    {
        //        //foreach (string imageUrl in imageUrls)
        //        //{
        //        //    Bitmap bitmap = null;
        //        //    try
        //        //    {
        //        //        using (WebClient webClient = new WebClient())
        //        //        {
        //        //            byte[] imageBytes = webClient.DownloadData(imageUrl);
        //        //            using (MemoryStream ms = new MemoryStream(imageBytes))
        //        //            {
        //        //                bitmap = new Bitmap(ms);
        //        //            }
        //        //        }
        //        //    }
        //        //    catch (Exception ex)
        //        //    {
        //        //        Console.WriteLine($"❌ Lỗi tải ảnh từ: {imageUrl} — {ex.Message}");
        //        //        return false;
        //        //    }

        //        //    //zpl
        //        //    string zplCommand = ConvertBitmapToZPL(bitmap);
        //        //    byte[] zplData = Encoding.ASCII.GetBytes(zplCommand);

        //        //    stream.Write(zplData, 0, zplData.Length);
        //        //    stream.Flush();

        //        //    Console.WriteLine($"✅ Đã gửi ảnh từ {imageUrl} thành công.");
        //        //}

        //        if (zplDatas != null && zplDatas.Count > 0)
        //        {
        //            foreach (var zplCommand in zplDatas)
        //            {
        //                byte[] zplData = Encoding.ASCII.GetBytes(zplCommand);

        //                stream.Write(zplData, 0, zplData.Length);
        //                stream.Flush();

        //                Console.WriteLine($"✅ Đã gửi ảnh thành công.");
        //            }
        //        }

        //        return true;
        //    }
        //}
        #endregion

        #region Máy in sài lệnh TSPL
        public static bool Lan_TSPL_Command(string printerIp, List<string> printLines, int widthMm, bool is_open_cash_drawer, int port = 9100)
        {
            try
            {
                using (TcpClient client = new TcpClient(printerIp, port))
                using (NetworkStream stream = client.GetStream())
                {
                    if (widthMm <= 58)
                        widthMm -= 4;

                    // Lệnh mở két kiểu ESC/POS
                    byte[] openDrawerCmd = new byte[] { 0x1B, 0x70, 0x00, 0x19, 0xFA };

                    // Xây dựng TSPL command từ text lines
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine($"SIZE {widthMm} mm,100 mm");
                    sb.AppendLine("GAP 3 mm,0");
                    sb.AppendLine("CLS");
                    sb.AppendLine("DIRECTION 0,0");
                    
                    // Thêm các dòng text từ printLines
                    int yPos = 10;
                    foreach (string line in printLines)
                    {
                        sb.AppendLine($"TEXT 10,{yPos},\"0\",0,1,1,\"{line}\"");
                        yPos += 20;
                    }
                    
                    sb.AppendLine("PRINT 1");
                    sb.AppendLine("CUT");
                    
                    byte[] tsplCmd = Encoding.ASCII.GetBytes(sb.ToString());

                    // Gửi lệnh in TSPL
                    stream.Write(tsplCmd, 0, tsplCmd.Length);
                    stream.Flush();

                    Console.WriteLine($"✅ Đã gửi TSPL text đến máy in LAN thành công.");

                    // 👉 Mở két sau khi in xong
                    if (is_open_cash_drawer)
                    {
                        stream.Write(openDrawerCmd, 0, openDrawerCmd.Length);
                        stream.Flush();
                        Console.WriteLine("💰 Đã gửi lệnh mở két tiền qua LAN.");
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi in qua LAN: {ex.Message}");
                return false;
            }
        }
        //public static bool Lan_TSPL_Command(string printerIp, List<string> imageUrls, int widthMm, int port = 9100)
        //{
        //    try
        //    {
        //        using (TcpClient client = new TcpClient(printerIp, port))
        //        using (NetworkStream stream = client.GetStream())
        //        {
        //            if (widthMm <= 58)
        //                widthMm -= 4;

        //            foreach (string imageUrl in imageUrls)
        //            {
        //                Bitmap bitmap = DownloadImage(imageUrl);
        //                if (bitmap == null)
        //                {
        //                    Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                    return false;
        //                }

        //                //Bitmap monoBmp = ConvertTo1Bpp(bitmap);
        //                byte[] bmpData = GetTSPLBitmapBytes(bitmap);

        //                int widthBytes = bitmap.Width / 8;
        //                int height = bitmap.Height;

        //                // Tính chiều cao nhãn theo pixel → mm (203 DPI chuẩn)
        //                const double DPI = 203.0;
        //                double heightMmFromPixel = height / DPI * 25.4;
        //                int heightMmActual = (int)Math.Ceiling(heightMmFromPixel);

        //                StringBuilder sb = new StringBuilder();
        //                sb.AppendLine($"SIZE {widthMm} mm,{heightMmActual} mm");
        //                sb.AppendLine("GAP 3 mm,0");
        //                sb.AppendLine("CLS");
        //                sb.AppendLine($"BITMAP 0,0,{widthBytes},{height},0,");

        //                byte[] header = Encoding.ASCII.GetBytes(sb.ToString());
        //                byte[] printCmd = Encoding.ASCII.GetBytes("\nPRINT 1\nCUT\n");

        //                byte[] finalData = new byte[header.Length + bmpData.Length + printCmd.Length];
        //                Buffer.BlockCopy(header, 0, finalData, 0, header.Length);
        //                Buffer.BlockCopy(bmpData, 0, finalData, header.Length, bmpData.Length);
        //                Buffer.BlockCopy(printCmd, 0, finalData, header.Length + bmpData.Length, printCmd.Length);

        //                stream.Write(finalData, 0, finalData.Length);
        //                stream.Flush();

        //                Console.WriteLine($"✅ Đã gửi ảnh từ {imageUrl} đến máy in LAN thành công.");
        //            }

        //            return true;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Lỗi in qua LAN: {ex.Message}");
        //        return false;
        //    }
        //}
        #endregion

        #endregion

        #region In Bluetooth
        /// <summary>
        /// Gửi lệnh in đến máy in kết nối Bluetooth
        /// </summary>
        public static bool SendToPrinterBluetooth(PrinterDevice printer, List<string> printLines, List<string> zplDatas, bool isAllowOpenCash)
        {
            var isOpenCash = false;
            // Nếu máy in được phép mở két và lệnh in gửi xuống yêu cầu mở phải mở két thì mới được mở
            if (printer.is_open_cash_drawer == true && isAllowOpenCash == true)
                isOpenCash = true;

            if (string.IsNullOrEmpty(printer.printer_name))
            {
                Console.WriteLine("❌ Lỗi: printer_ip không được để trống cho kết nối Bluetooth (dạng MAC:GUID)");
                return false;
            }

            // Máy in sài lệnh ZPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.ZPL)
            {
                return Bluetooth_ZPL_Command(printer.printer_name, printLines, zplDatas, isOpenCash);
            }
            
            // Máy in sài lệnh TSPL
            if (printer.printer_mode == (int)CoreContant.printer_mode.TSPL)
            {
                return Bluetooth_TSPL_Command(printer.printer_name, printLines, printer.paper_size_width ?? 80, isOpenCash);
            }
            
            var isUseGSv0 = false;
            // Máy in sài lệnh GSv0
            if (printer.printer_mode == (int)CoreContant.printer_mode.EscGSv0)
            {
                isUseGSv0 = true;
            }
            
            // Máy in sài lệnh ESC/POS (mặc định)
            return Bluetooth_EscPos_Command(
                printer.printer_name,
                printLines,
                printer.paper_size_width ?? 80,
                printer.is_color_inversion ?? false,
                isOpenCash,
                isUseGSv0
            );
        }

        #region Máy in sài lệnh ESC/POS
        public static bool Bluetooth_EscPos_Command(
            string printerIp,
            List<string> printLines,
            int widthPaper,
            bool is_color_inversion,
            bool is_open_cash_drawer,
            bool isUseGSv0 = false)
        {
            try
            {
                using (BluetoothClient client = new BluetoothClient())
                {
                    string address = printerIp.Split(':')[0];
                    string service = printerIp.Split(':')[1];

                    client.Connect(
                        new InTheHand.Net.BluetoothEndPoint(
                            InTheHand.Net.BluetoothAddress.Parse(address),
                            Guid.Parse(service)
                        )
                    );

                    if (!client.Connected)
                        return false;

                    using (NetworkStream stream = client.GetStream())
                    {
                        // ===============================
                        // 1️ RESET + CLEAR STATE (1 LẦN)
                        // ===============================
                        stream.Write(new byte[] { 0x1B, 0x40 }, 0, 2);       // ESC @
                        stream.Write(new byte[] { 0x1D, 0x42, 0x00 }, 0, 3); // GS B 0
                        stream.Write(new byte[] { 0x1B, 0x61, 0x00 }, 0, 3); // Align left

                        // ===============================
                        // 2️ IN NỘI DUNG TEXT
                        // ===============================
                        if (printLines == null || printLines.Count == 0)
                        {
                            Console.WriteLine("❌ printLines không có dữ liệu để in");
                            return false;
                        }

                        // Gửi các dòng text
                        foreach (string line in printLines)
                        {
                            byte[] lineData = Encoding.UTF8.GetBytes(line + "\n");
                            stream.Write(lineData, 0, lineData.Length);
                            Thread.Sleep(20);
                        }

                        // ===============================
                        // 3️ CẮT GIẤY (SAU CÙNG)
                        // ===============================
                        stream.Write(new byte[] { 0x1D, 0x56, 0x00 }, 0, 3); // Full cut

                        // ===============================
                        // 4️ MỞ KÉT (NẾU CÓ)
                        // ===============================
                        if (is_open_cash_drawer)
                        {
                            byte[] openDrawer = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
                            stream.Write(openDrawer, 0, openDrawer.Length);
                        }

                        stream.Flush();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Lỗi Bluetooth ESC/POS: " + ex);
                return false;
            }
        }

        //public static bool Bluetooth_EscPos_Command(string printerIp, List<string> imageUrls, int widthPaper, bool is_color_inversion, bool is_open_cash_drawer, bool isUseGSv0 = false)
        //{
        //    try
        //    {
        //        using (BluetoothClient client = new BluetoothClient())
        //        {
        //            string address = printerIp.Split(':')[0];
        //            string service = printerIp.Split(':')[1];

        //            client.Connect(
        //                new InTheHand.Net.BluetoothEndPoint(
        //                    InTheHand.Net.BluetoothAddress.Parse(address),
        //                    Guid.Parse(service)
        //                )
        //            );

        //            if (!client.Connected)
        //                return false;

        //            using (NetworkStream stream = client.GetStream())
        //            {
        //                foreach (string imageUrl in imageUrls)
        //                {
        //                    Bitmap bitmap = DownloadImage(imageUrl);
        //                    if (bitmap == null)
        //                    {
        //                        Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                        return false;
        //                    }

        //                    byte[] escPosCommand = null;
        //                    if (isUseGSv0 == true)
        //                    {
        //                        escPosCommand = ConvertImageToEscPos_GSv0_1Bpp(bitmap);
        //                    }
        //                    else
        //                    {
        //                        if (widthPaper == 58 || widthPaper == 50)
        //                        {
        //                            escPosCommand = ConvertImageToEscPos_58(bitmap, is_color_inversion);

        //                        }
        //                        else
        //                        {
        //                            escPosCommand = ConvertImageToEscPos_80(bitmap, widthPaper, is_color_inversion);
        //                        }
        //                    }

        //                    // Căn giữa
        //                    byte[] alignCenter = { 0x1B, 0x61, 0x01 };
        //                    stream.Write(alignCenter, 0, alignCenter.Length);

        //                    // Gửi ảnh
        //                    stream.Write(escPosCommand, 0, escPosCommand.Length);

        //                    // Xuống dòng
        //                    byte[] newLine = { 0x0A };
        //                    stream.Write(newLine, 0, newLine.Length);

        //                    // Cắt giấy
        //                    byte[] cut = { 0x1D, 0x56, 0x00 };
        //                    stream.Write(cut, 0, cut.Length);
        //                }

        //                // 👉 MỞ KÉT TIỀN
        //                if (is_open_cash_drawer)
        //                {
        //                    byte[] openDrawer = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
        //                    stream.Write(openDrawer, 0, openDrawer.Length);
        //                    Console.WriteLine("💰 Đã gửi lệnh mở két qua Bluetooth.");
        //                }

        //                return true;
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine("❌ Lỗi Bluetooth ESC/POS: " + ex.Message);
        //        return false;
        //    }
        //}
        #endregion

        #region Máy in sài lệnh ZPL
        public static bool Bluetooth_ZPL_Command(string printerIp, List<string> printLines, List<string> zplDatas, bool is_open_cash_drawer)
        {
            try
            {
                using (BluetoothClient client = new BluetoothClient())
                {
                    string address = printerIp.Split(':')[0];
                    string service = printerIp.Split(':')[1];

                    client.Connect(new InTheHand.Net.BluetoothEndPoint(
                        InTheHand.Net.BluetoothAddress.Parse(address),
                        Guid.Parse(service)
                    ));

                    if (!client.Connected)
                        return false;

                    using (NetworkStream stream = client.GetStream())
                    {
                        if (zplDatas != null && zplDatas.Count > 0)
                        {
                            foreach (string zplCommand in zplDatas)
                            {
                                if (string.IsNullOrWhiteSpace(zplCommand))
                                    continue;

                                byte[] zplData = Encoding.ASCII.GetBytes(zplCommand);

                                stream.Write(zplData, 0, zplData.Length);
                                stream.Flush();

                                Console.WriteLine("✅ Đã gửi ZPL thành công.");
                            }
                        }

                        // 👉 Sau khi in xong, nếu cần mở két
                        if (is_open_cash_drawer)
                        {
                            // ESC p m t1 t2
                            byte[] openDrawerCmd = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
                            stream.Write(openDrawerCmd, 0, openDrawerCmd.Length);
                            stream.Flush();

                            Console.WriteLine("💰 Đã gửi lệnh mở két qua Bluetooth ZPL.");
                        }

                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Lỗi Bluetooth_ZPL_Command: " + ex.Message);
                return false;
            }
        }
        //public static bool Bluetooth_ZPL_Command(string printerIp, List<string> imageUrls, List<string> zplDatas, bool is_open_cash_drawer)
        //{
        //    try
        //    {
        //        using (BluetoothClient client = new BluetoothClient())
        //        {
        //            string address = printerIp.Split(':')[0];
        //            string service = printerIp.Split(':')[1];
        //            client.Connect(new InTheHand.Net.BluetoothEndPoint(InTheHand.Net.BluetoothAddress.Parse(address), Guid.Parse(service)));
        //            if (!client.Connected) { return false; }
        //            using (NetworkStream stream = client.GetStream())
        //            {
        //                if (zplDatas != null && zplDatas.Count > 0)
        //                {
        //                    foreach (string zplCommand in zplDatas)
        //                    {
        //                        byte[] zplData = Encoding.ASCII.GetBytes(zplCommand);

        //                        stream.Write(zplData, 0, zplData.Length);
        //                        stream.Flush();

        //                        Console.WriteLine($"✅ Đã gửi ảnh thành công.");
        //                    }
        //                }

        //                return true;
        //            }
        //        }
        //    }
        //    catch(Exception ex)
        //    {
        //        return false;
        //    }           
        //}
        #endregion

        #region Máy in sài lệnh TSPL
        public static bool Bluetooth_TSPL_Command(string printerIp, List<string> printLines, int widthMm, bool is_open_cash_drawer)
        {
            try
            {
                using (BluetoothClient client = new BluetoothClient())
                {
                    if (widthMm <= 58)
                        widthMm -= 4;

                    string address = printerIp.Split(':')[0];
                    string service = printerIp.Split(':')[1];

                    client.Connect(new InTheHand.Net.BluetoothEndPoint(
                        InTheHand.Net.BluetoothAddress.Parse(address),
                        Guid.Parse(service)
                    ));

                    if (!client.Connected) { return false; }

                    using (NetworkStream stream = client.GetStream())
                    {
                        // Xây dựng TSPL command từ text lines
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine($"SIZE {widthMm} mm,100 mm");
                        sb.AppendLine("GAP 3 mm,0");
                        sb.AppendLine("CLS");
                        sb.AppendLine("DIRECTION 0,0");
                        
                        // Thêm các dòng text từ printLines
                        int yPos = 10;
                        foreach (string line in printLines)
                        {
                            sb.AppendLine($"TEXT 10,{yPos},\"0\",0,1,1,\"{line}\"");
                            yPos += 20;
                        }
                        
                        sb.AppendLine("PRINT 1");
                        sb.AppendLine("CUT");
                        
                        byte[] tsplCmd = Encoding.ASCII.GetBytes(sb.ToString());

                        stream.Write(tsplCmd, 0, tsplCmd.Length);
                        stream.Flush();

                        Console.WriteLine($"✅ Đã in TSPL text qua Bluetooth thành công.");

                        // 👉 Mở két sau khi in xong
                        if (is_open_cash_drawer)
                        {
                            byte[] openDrawerCmd = { 0x1B, 0x70, 0x00, 0x19, 0xFA };
                            stream.Write(openDrawerCmd, 0, openDrawerCmd.Length);
                            stream.Flush();
                            Console.WriteLine("💰 Đã gửi lệnh mở két qua Bluetooth TSPL.");
                        }

                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Lỗi Bluetooth TSPL: " + ex.Message);
                return false;
            }
        }
        //public static bool Bluetooth_TSPL_Command(string printerIp, List<string> imageUrls, int widthMm)
        //{
        //    try
        //    {
        //        using (BluetoothClient client = new BluetoothClient())
        //        {
        //            if (widthMm <= 58)
        //                widthMm -= 4;

        //            string address = printerIp.Split(':')[0];
        //            string service = printerIp.Split(':')[1];

        //            client.Connect(new InTheHand.Net.BluetoothEndPoint(
        //                InTheHand.Net.BluetoothAddress.Parse(address),
        //                Guid.Parse(service)
        //            ));

        //            if (!client.Connected) { return false; }

        //            using (NetworkStream stream = client.GetStream())
        //            {
        //                foreach (string imageUrl in imageUrls)
        //                {
        //                    Bitmap bitmap = DownloadImage(imageUrl);
        //                    if (bitmap == null)
        //                    {
        //                        Console.WriteLine($"❌ Không thể tải ảnh từ URL: {imageUrl}");
        //                        return false;
        //                    }

        //                    //Bitmap monoBmp = ConvertTo1Bpp(bitmap);
        //                    byte[] bmpData = GetTSPLBitmapBytes(bitmap);

        //                    int widthBytes = bitmap.Width / 8;
        //                    int height = bitmap.Height;

        //                    const double DPI = 203.0;
        //                    double heightMmFromPixel = height / DPI * 25.4;
        //                    int heightMmActual = (int)Math.Ceiling(heightMmFromPixel);

        //                    StringBuilder sb = new StringBuilder();
        //                    sb.AppendLine($"SIZE {widthMm} mm,{heightMmActual} mm");
        //                    sb.AppendLine("GAP 3 mm,0");
        //                    sb.AppendLine("CLS");
        //                    sb.AppendLine($"BITMAP 0,0,{widthBytes},{height},0,");

        //                    byte[] header = Encoding.ASCII.GetBytes(sb.ToString());
        //                    byte[] printCmd = Encoding.ASCII.GetBytes("\nPRINT 1\nCUT\n");

        //                    byte[] finalData = new byte[header.Length + bmpData.Length + printCmd.Length];
        //                    Buffer.BlockCopy(header, 0, finalData, 0, header.Length);
        //                    Buffer.BlockCopy(bmpData, 0, finalData, header.Length, bmpData.Length);
        //                    Buffer.BlockCopy(printCmd, 0, finalData, header.Length + bmpData.Length, printCmd.Length);

        //                    stream.Write(finalData, 0, finalData.Length);
        //                    stream.Flush();

        //                    Console.WriteLine($"✅ Đã in ảnh từ {imageUrl} qua Bluetooth thành công.");
        //                }

        //                return true;
        //            }
        //        }
        //    }
        //    catch(Exception ex)
        //    {
        //        return false;
        //    }         
        //}
        #endregion

        #endregion

        #region non action
        // Tải ảnh về thành bitmap
        private static Bitmap DownloadImage(string url)
        {
            try
            {
                WebRequest request = WebRequest.Create(url);
                using (WebResponse response = request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        stream.CopyTo(ms); // copy toàn bộ stream vào bộ nhớ
                        ms.Position = 0;
                        using (Image img = Image.FromStream(ms))
                        {
                            // Clone lại ảnh thành dạng Bitmap "thật sự" (tránh lỗi sau này)
                            return new Bitmap(img);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Lỗi khi tải ảnh: " + ex.Message);
                return null;
            }
        }

        // Thêm margin để in ảnh
        private static Bitmap AddMargin(Bitmap original, int margin)
        {
            int newWidth = original.Width + margin * 2;
            int newHeight = ((original.Height +120 -1)/24) * 24; // Thêm margin cho cả chiều cao

            Bitmap paddedImage = new Bitmap(newWidth, newHeight);
            using (Graphics g = Graphics.FromImage(paddedImage))
            {
                g.Clear(Color.White); // Đặt nền trắng
                g.DrawImage(original, margin, 0, original.Width, original.Height); // Căn giữa đúng
            }
            return paddedImage;
        }

        // Thêm margin chỉ theo chiều ngang để in ảnh
        private static Bitmap AddMarginHorizontalOnly(Bitmap original, int margin)
        {
            if (margin <= 0) return original;

            int newWidth = original.Width + margin * 2;
            int newHeight = original.Height; // ❗ Giữ nguyên chiều cao, KHÔNG cộng thêm
            Bitmap paddedImage = new Bitmap(newWidth, newHeight);
            using (Graphics g = Graphics.FromImage(paddedImage))
            {
                g.Clear(Color.White);
                g.DrawImage(original, margin, 0, original.Width, original.Height); // chỉ căn giữa ngang
            }
            return paddedImage;
        }


        // Hỗ trợ chuyển ảnh về dạng 1 Bpp (dùng riêng cho lệnh in tspl)
        private static Bitmap ConvertTo1Bpp(Bitmap original)
        {
            int width = original.Width;
            int height = original.Height;
            Bitmap monoBmp = new Bitmap(width, height, PixelFormat.Format1bppIndexed);

            BitmapData bmpData = monoBmp.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format1bppIndexed);

            int stride = bmpData.Stride;
            IntPtr ptr = bmpData.Scan0;
            int bytes = stride * height;
            byte[] pixels = new byte[bytes];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color c = original.GetPixel(x, y);
                    bool isBlack = c.GetBrightness() < 0.5;

                    if (isBlack)
                    {
                        int index = y * stride + (x >> 3);
                        pixels[index] |= (byte)(0x80 >> (x & 0x7));
                    }
                }
            }

            Marshal.Copy(pixels, 0, ptr, bytes);
            monoBmp.UnlockBits(bmpData);

            return monoBmp;
        }

        // Hỗ trợ chuyển đổi bitmap về dạng máy tspl đọc được
        private static byte[] GetTSPLBitmapBytes(Bitmap bmp)
        {
            int width = bmp.Width;
            int height = bmp.Height;
            int bytesPerLine = width / 8;
            MemoryStream ms = new MemoryStream();

            for (int y = 0; y < height; y++)
            {
                byte currentByte = 0;
                int bitCount = 0;

                for (int x = 0; x < width; x++)
                {
                    Color pixel = bmp.GetPixel(x, y);
                    bool isBlack = pixel.GetBrightness() > 0.5;

                    currentByte <<= 1;
                    if (isBlack) currentByte |= 1;
                    bitCount++;

                    if (bitCount == 8)
                    {
                        ms.WriteByte(currentByte);
                        currentByte = 0;
                        bitCount = 0;
                    }
                }

                if (bitCount > 0)
                {
                    currentByte <<= (8 - bitCount);
                    ms.WriteByte(currentByte);
                }
            }

            return ms.ToArray();
        }

        // Test in thử máy tspl
        private static bool SendTSPLCommand(NetworkStream stream)
        {
            string tsplCommand = @"SIZE 60 mm, 40 mm
            GAP 2 mm, 0
            CLS
            TEXT 100,100,""3"",0,1,1,""chuyển từ chọn nhiều sang chọn 1""
            PRINT 1";

            try
            {
                byte[] commandBytes = Encoding.ASCII.GetBytes(tsplCommand + "\r\n");
                stream.Write(commandBytes, 0, commandBytes.Length);
                stream.Flush();

                Console.WriteLine("✅ Đã gửi lệnh TSPL thành công.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Lỗi khi gửi TSPL: {ex.Message}");
                return false;
            }
        }

        // Hỗ trợ chuyển đổi bitmap về dạng máy zpl đọc được
        public static string ConvertBitmapToZPL(Bitmap bitmap)
        {
            try
            {
                // Resize ảnh nếu cần
                Bitmap resized = new Bitmap(bitmap, new System.Drawing.Size(570, 350));

                // Tạo ảnh trung gian RGB để xử lý màu
                Bitmap rgbBitmap = new Bitmap(resized.Width, resized.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(rgbBitmap))
                {
                    g.Clear(Color.White);
                    g.DrawImage(resized, 0, 0);
                }

                int width = rgbBitmap.Width;
                int height = rgbBitmap.Height;
                int widthBytes = (width + 7) / 8;
                int imageDataLength = height * widthBytes;
                byte[] imageData = new byte[imageDataLength];

                // Chuyển sang ảnh 1-bit theo ngưỡng sáng
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        Color pixel = rgbBitmap.GetPixel(x, y);
                        float brightness = pixel.GetBrightness();
                        if (brightness < 0.5f) // Đủ tối thì là đen
                        {
                            int byteIndex = y * widthBytes + x / 8;
                            int bitIndex = 7 - (x % 8);
                            imageData[byteIndex] |= (byte)(1 << bitIndex);
                        }
                    }
                }

                // Tạo chuỗi ZPL
                StringBuilder zpl = new StringBuilder();
                zpl.AppendLine("^XA");
                zpl.AppendLine("^PW600");
                zpl.AppendLine($"^LL{height}");
                zpl.AppendLine("^FO20,20");
                zpl.AppendLine($"^GFA,{imageData.Length},{imageData.Length},{widthBytes},");

                for (int i = 0; i < imageData.Length; i++)
                {
                    zpl.AppendFormat("{0:X2}", imageData[i]);
                    if ((i + 1) % widthBytes == 0)
                        zpl.AppendLine();
                }

                zpl.AppendLine("^FS");
                zpl.AppendLine("^XZ");

                // Dọn dẹp
                rgbBitmap.Dispose();
                resized.Dispose();

                return zpl.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi khi chuyển bitmap sang ZPL: {ex.Message}");
                throw;
            }
        }

        private static Bitmap TrimVerticalWhitespace(Bitmap src, bool is_color_inversion, int threshold = 240)
        {
            int w = src.Width, h = src.Height;
            if (w <= 0 || h <= 0) return src;

            // Cho phép 1 ít "nhiễu" đen trên mỗi hàng vẫn coi là trắng (viền mờ/AA)
            int noiseAllowancePerRow = Math.Max(2, w / 200); // ~0.5% bề ngang

            bool WillPrintBlack(int gray) =>
                is_color_inversion ? (gray > threshold)
                                 : (gray <= threshold);

            int CountInk(int y)
            {
                int ink = 0;
                for (int x = 0; x < w; x++)
                {
                    Color c = src.GetPixel(x, y);
                    if (WillPrintBlack((c.R + c.G + c.B) / 3))
                    {
                        if (++ink > noiseAllowancePerRow) break; // đủ để coi là "có mực"
                    }
                }
                return ink;
            }

            // 1) Tính bottomTrim: số hàng trắng ở dưới
            int bottom = h - 1;
            for (; bottom >= 0; bottom--)
                if (CountInk(bottom) > noiseAllowancePerRow) break;

            if (bottom < 0) return src; // ảnh trắng hoàn toàn

            int bottomTrim = (h - 1) - bottom;

            // 2) Tính topWhitespace: số hàng trắng ở trên (để làm "nắp an toàn")
            int topWhitespace = 0;
            for (int y = 0; y < h; y++)
            {
                if (CountInk(y) > noiseAllowancePerRow) break;
                topWhitespace++;
            }

            // 3) Cắt thêm ở trên = 1/2 phần đã cắt dưới, nhưng không quá trắng thực tế ở trên
            int extraTop = Math.Min(bottomTrim / 2, topWhitespace);

            int newTop = extraTop;
            if (newTop > bottom) return src; // an toàn: tránh rỗng

            int newHeight = bottom - newTop + 1;
            if (newHeight <= 0) return src;

            var crop = new Bitmap(w, newHeight);
            using (var g = Graphics.FromImage(crop))
            {
                g.Clear(Color.White);
                g.DrawImage(
                    src,
                    new Rectangle(0, 0, w, newHeight),
                    new Rectangle(0, newTop, w, newHeight),
                    GraphicsUnit.Pixel
                );
            }
            return crop;
        }


        // Hỗ trợ chuyển đổi bitmap về dạng esc pos khổ giấy 80 đọc được
        private static byte[] ConvertImageToEscPos_80(Bitmap bitmap, int widthPaper, bool is_color_inversion)
        {
            int margin = Math.Max(0, (widthPaper - bitmap.Width) / 2);
            bitmap = AddMarginHorizontalOnly(bitmap, margin);

            // Trim viền trắng trên/dưới để khỏi feed giấy vô ích
            bitmap = TrimVerticalWhitespace(bitmap, is_color_inversion);                  

            int width = bitmap.Width;
            int height = bitmap.Height;

            using (MemoryStream ms = new MemoryStream())
            {
                // Reset máy in
                byte[] escReset = { 0x1B, 0x40 };
                ms.Write(escReset, 0, escReset.Length);

                // Tắt chế độ in ngược (nếu máy in hỗ trợ)
                byte[] disableInvertMode = { 0x1D, 0x42, 0x00 };
                ms.Write(disableInvertMode, 0, disableInvertMode.Length);

                // Cấu hình khoảng cách dòng
                ms.Write(new byte[] { 0x1B, 0x33, 0x00 }, 0, 3);

                for (int y = 0; y < height; y += 24)
                {
                    // Gửi lệnh ESC * (24-dot mode)
                    ms.Write(new byte[] { 0x1B, 0x2A, 33, (byte)(width % 256), (byte)(width / 256) }, 0, 5);

                    for (int x = 0; x < width; x++)
                    {
                        byte[] slice = new byte[3];
                        for (int b = 0; b < 3; b++)
                        {
                            byte sliceByte = 0;

                            for (int bit = 0; bit < 8; bit++)
                            {
                                int yy = y + (b * 8) + bit;
                                if (yy < height)
                                {
                                    Color pixelColor = bitmap.GetPixel(x, yy);
                                    int gray = (pixelColor.R + pixelColor.G + pixelColor.B) / 3;

                                    // Điều chỉnh ngưỡng để in chính xác hơn
                                    bool isBlack = is_color_inversion ? (gray > 128) : (gray <= 128);

                                    if (isBlack) // Nếu nhỏ hơn ngưỡng thì in màu đen
                                    {
                                        sliceByte |= (byte)(1 << (7 - bit));
                                    }
                                }
                            }
                            slice[b] = sliceByte;
                        }
                        ms.Write(slice, 0, slice.Length);
                    }                   
                }
                // Xuống dòng
                ms.WriteByte(0x0A);

                // 🔴 Lệnh Cắt Giấy (Thêm ở cuối)
                byte[] cutPaper = { 0x1D, 0x56, 0x41, 0x00 };
                ms.Write(cutPaper, 0, cutPaper.Length);

                return ms.ToArray();
            }
        }

        // Hỗ trợ chuyển đổi bitmap về dạng esc pos khổ giấy 58 đọc được
        private static byte[] ConvertImageToEscPos_58(Bitmap bitmap, bool is_color_inversion, int widthPaper = 384)
        {
            int margin = Math.Max(0, (widthPaper - bitmap.Width) / 2);
            bitmap = AddMarginHorizontalOnly(bitmap, margin);

            // Trim viền trắng trên/dưới để khỏi feed giấy vô ích
            bitmap = TrimVerticalWhitespace(bitmap, is_color_inversion);

            int width = bitmap.Width;
            int height = bitmap.Height;

            using (MemoryStream ms = new MemoryStream())
            {
                // Reset máy in
                byte[] escReset = { 0x1B, 0x40 };
                ms.Write(escReset, 0, escReset.Length);

                // Tắt chế độ in ngược (nếu máy in hỗ trợ)
                byte[] disableInvertMode = { 0x1D, 0x42, 0x01 };
                ms.Write(disableInvertMode, 0, disableInvertMode.Length);

                // Cấu hình khoảng cách dòng
                ms.Write(new byte[] { 0x1B, 0x33, 0x00 }, 0, 3);

                for (int y = 0; y < height; y += 24)
                {
                    // Gửi lệnh ESC * (24-dot mode)
                    ms.Write(new byte[] { 0x1B, 0x2A, 33, (byte)(width % 256), (byte)(width / 256) }, 0, 5);

                    for (int x = 0; x < width; x++)
                    {
                        byte[] slice = new byte[3];
                        for (int b = 0; b < 3; b++)
                        {
                            byte sliceByte = 0;
                            for (int bit = 0; bit < 8; bit++)
                            {
                                int yy = y + (b * 8) + bit;
                                if (yy < height)
                                {
                                    Color pixelColor = bitmap.GetPixel(x, yy);
                                    int gray = (pixelColor.R + pixelColor.G + pixelColor.B) / 3;

                                    bool isBlack = is_color_inversion ? (gray > 128) : (gray <= 128);

                                    if (isBlack) // Nếu nhỏ hơn ngưỡng thì in màu đen
                                    {
                                        sliceByte |= (byte)(1 << (7 - bit));
                                    }
                                }
                            }
                            slice[b] = sliceByte;
                        }
                        ms.Write(slice, 0, slice.Length);
                    }

                    // Xuống dòng
                    ms.WriteByte(0x0A);
                }

                // Cắt giấy
                byte[] cutPaper = { 0x1D, 0x56, 0x00 };
                ms.Write(cutPaper, 0, cutPaper.Length);
                return ms.ToArray();
            }
        }

        private static byte[] ConvertImageToEscPos_GSv0_1Bpp(Bitmap originalBitmap)
        {
            Bitmap bitmap = ConvertTo1Bpp(originalBitmap);

            int width = bitmap.Width;
            int height = bitmap.Height;
            int bytesPerLine = (width + 7) / 8;

            using (MemoryStream ms = new MemoryStream())
            {
                byte[] header =
                {
                    0x1D, 0x76, 0x30, 0x00,
                    (byte)(bytesPerLine % 256),
                    (byte)(bytesPerLine / 256),
                    (byte)(height % 256),
                    (byte)(height / 256)
                };

                ms.Write(header, 0, header.Length);

                BitmapData data = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.ReadOnly,
                    PixelFormat.Format1bppIndexed);

                int stride = data.Stride;
                byte[] raw = new byte[stride * height];
                Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                bitmap.UnlockBits(data);

                for (int y = 0; y < height; y++)
                {
                    int offset = y * stride;
                    for (int x = 0; x < bytesPerLine; x++)
                    {
                        ms.WriteByte(raw[offset + x]);
                    }
                }

                ms.WriteByte(0x0A);
                return ms.ToArray();
            }
        }
        #endregion     
    }
}
