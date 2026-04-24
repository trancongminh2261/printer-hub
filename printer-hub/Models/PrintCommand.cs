using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MonaPrinterHub.Models
{
    /// <summary>
    /// Model đại diện cho lệnh in đang chờ xử lý
    /// Được lấy từ API long polling
    /// </summary>
    public class PrintCommand
    {
        /// <summary>
        /// ID lệnh in (unique)
        /// </summary>
        public int? id { get; set; }

        /// <summary>
        /// ID hóa đơn/đơn hàng
        /// </summary>
        public int? order_id { get; set; }

        /// <summary>
        /// ID chi tiết món (dùng cho Label/KitchenReceipt để track từng detail)
        /// </summary>
        public int? order_detail_id { get; set; }

        /// <summary>
        /// ID tài khoản tạo lệnh in
        /// </summary>
        public int? account_id { get; set; }

        /// <summary>
        /// ID quầy in (station) nhận lệnh
        /// Dùng để định tuyến đến đúng máy in
        /// </summary>
        public int? station_id { get; set; }

        /// <summary>
        /// Loại in:
        /// 1 - Hóa đơn (Bill)
        /// 2 - Tem nhãn (Label)
        /// 3 - Phiếu chế biến (KitchenReceipt)
        /// </summary>
        public int? print_type { get; set; }

        /// <summary>
        /// JSON data nội dung in (OrderInvoiceDataDto)
        /// Dùng để render phiếu in
        /// </summary>
        public string content_json { get; set; }

        /// <summary>
        /// Trạng thái xử lý:
        /// 1 - Chờ in (Pending)
        /// 2 - Đã in (Completed)
        /// 3 - Lỗi khi in (Failed)
        /// </summary>
        public int? status { get; set; }

        /// <summary>
        /// Thông báo lỗi (nếu in thất bại)
        /// </summary>
        public string error_message { get; set; }

        /// <summary>
        /// Branch ID (để routing tới máy in đúng branch)
        /// </summary>
        public int? branch_id { get; set; }

        /// <summary>
        /// Số lần thử in lại (retry count)
        /// </summary>
        public int? retry_count { get; set; } = 0;

        /// <summary>
        /// Thông tin máy in (PrinterDevice)
        /// </summary>
        public string printer_device_json { get; set; }
    }
}
