using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MonaPrinterHub.Models
{
    /// <summary>
    /// Model đại diện cho thiết bị máy in
    /// Sử dụng snake_case để phù hợp với API
    /// </summary>
    public class PrinterDevice
    {
        /// <summary>
        /// ID duy nhất của máy in
        /// </summary>
        public int? id { get; set; }

        /// <summary>
        /// Tên máy in
        /// - USB: Tên thiết bị USB
        /// - LAN: IP address (ví dụ: 192.168.1.100)
        /// - Bluetooth: MAC address (ví dụ: AA:BB:CC:DD:EE:FF)
        /// </summary>
        public string printer_name { get; set; }

        /// <summary>
        /// Loại in
        /// 1 - In hóa đơn
        /// 2 - In tem
        /// 3 - In phiếu chế biến
        /// </summary>
        public int? type { get; set; }

        /// <summary>
        /// Chiều cao giấy (mm)
        /// - In hóa đơn: auto tính, không cần set
        /// - In tem: chiều cao nhãn
        /// </summary>
        public int? paper_size_height { get; set; }

        /// <summary>
        /// Chiều rộng giấy (mm)
        /// Các giá trị tiêu chuẩn: 80, 58, 50, 40
        /// </summary>
        public int? paper_size_width { get; set; }

        /// <summary>
        /// Loại kết nối
        /// 1 - USB
        /// 2 - LAN
        /// 3 - Bluetooth
        /// 4 - Direct (POS tích hợp)
        /// </summary>
        public int? type_connect { get; set; }

        /// <summary>
        /// Trạng thái hoạt động
        /// </summary>
        public bool? is_active { get; set; }

        /// <summary>
        /// Lệnh in
        /// 1 - ESC/POS (mặc định)
        /// 2 - ZPL (Zebra)
        /// 3 - TSPL (Thermal)
        /// 4 - ESC/GSv0 (máy cũ)
        /// </summary>
        public int? printer_mode { get; set; }

        /// <summary>
        /// ===== Fields USB =====
        /// Vendor ID (USB)
        /// Dùng để xác định máy in USB cùng với printer_pid
        /// </summary>
        public int? printer_vid { get; set; }

        /// <summary>
        /// Product ID (USB)
        /// Dùng cùng với printer_vid để xác định máy in USB
        /// </summary>
        public int? printer_pid { get; set; }

        /// <summary>
        /// Instance ID (USB)
        /// ID duy nhất khi có nhiều máy in cùng VID/PID
        /// Lấy từ Device Manager Device Instance Path
        /// </summary>
        public string printer_instance_id { get; set; }

        /// <summary>
        /// Cổng mạng (LAN)
        /// Mặc định: 9100
        /// </summary>
        public int? lan_port { get; set; } = 9100;

        /// <summary>
        /// ===== Cải tiến in =====
        /// Đảo ngược màu
        /// - true: Ảnh bị ngược (in màu đen → trắng)
        /// - false: In bình thường
        /// </summary>
        public bool? is_color_inversion { get; set; } = false;

        /// <summary>
        /// Hỗ trợ mở ngăn tiền (cash drawer)
        /// </summary>
        public bool? is_open_cash_drawer { get; set; } = false;

        /// <summary>
        /// ID chi nhánh (Guid)
        /// Dùng để group máy in theo chi nhánh
        /// </summary>
        public int? branch_id { get; set; }

        /// <summary>
        /// Timeout kết nối (ms)
        /// Mặc định: 5000ms
        /// </summary>
        public int? connection_timeout { get; set; } = 5000;

        /// <summary>
        /// Dùng driver sẵn có (Windows Printer)
        /// - true: Dùng driver cài sẵn (Usb_Driver_Command)
        /// - false: Dùng USB trực tiếp qua VID/PID (LibUsbDotNet)
        /// </summary>
        public bool? is_direct_driver { get; set; } = false;

        /// <summary>
        /// Property đối với WPF binding - ánh xạ tới printer_name
        /// Dùng cho XAML DataGrid hiển thị tên/IP máy in
        /// </summary>
        public string DeviceName => printer_name;

        public int? station_id { get; set; }

        /// <summary>
        /// Tên khổ giấy (text)
        /// Tính toán từ paper_size_width
        /// Dùng cho XAML ComboBox binding
        /// </summary>
        public string paper_size_widthName
        {
            get
            {
                if (paper_size_width == 40)
                    return "40mm";
                else if (paper_size_width == 50)
                    return "50mm";
                else if (paper_size_width == 58)
                    return "58mm";
                else if (paper_size_width == 80)
                    return "80mm";
                else if (paper_size_width.HasValue)
                    return paper_size_width.Value.ToString() + "mm";
                else
                    return null;
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    paper_size_width = null;
                }
                else if (int.TryParse(value?.Replace("mm", "").Trim(), out int result))
                {
                    paper_size_width = result;
                }
            }
        }

        /// <summary>
        /// Màu nền hàng trong DataGrid
        /// Xanh nếu active, xám nếu không
        /// Dùng cho XAML DataGrid.RowStyle binding
        /// </summary>
        public System.Windows.Media.Brush RowColor
        {
            get
            {
                if (is_active == true)
                {
                    return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(255, 248, 251, 255)); // #FFF8FBFF
                }
                else
                {
                    return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(255, 220, 220, 220)); // #FFDCDCDC
                }
            }
        }

        public override string ToString()
        {
            return $"PrinterDevice: {printer_name ?? "Unknown"} (Type: {type_connect})";
        }
    }
}
