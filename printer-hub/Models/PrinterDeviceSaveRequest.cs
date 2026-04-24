using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MonaPrinterHub.Models
{
    /// <summary>
    /// DTO dùng để gửi lên API (không có WPF properties)
    /// </summary>
    public class PrinterDeviceSaveRequest
    {
        public int? id { get; set; }

        public string printer_name { get; set; }
        public int? type { get; set; }
        public int? paper_size_height { get; set; }
        public int? paper_size_width { get; set; }
        public int? type_connect { get; set; }
        public bool? is_active { get; set; }
        public int? printer_mode { get; set; }

        public int? printer_vid { get; set; }
        public int? printer_pid { get; set; }
        public string printer_instance_id { get; set; }

        public int? lan_port { get; set; } = 9100;

        public bool? is_color_inversion { get; set; } = false;
        public bool? is_open_cash_drawer { get; set; } = false;
        public int? branch_id { get; set; }
        public int? connection_timeout { get; set; } = 5000;
        public bool? is_direct_driver { get; set; } = false;

        public int? station_id { get; set; }
    }
}
