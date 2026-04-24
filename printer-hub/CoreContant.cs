using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace printer
{
    public class CoreContant
    {
        public static readonly string DOMAIN_FNB = "https://api-1sorder.up.railway.app";

        //Folder lưu dữ liệu theo chi nhánh
        public static readonly string BRANCH_FOLDER = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "1sorder", "{branch_id}");        
        //Key dùng để check mã xác thực
        public static readonly string KEY_AUTHEN = "8f3a6b6e-1c2d-4e8f-9b67-a9d5c3f7b2e1";
        //File lưu thông tin xác thực
        public static readonly string FILE_AUTHEN_NAME = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "1sorder", "data.mona");
        //Key xác thực trên header
        public static readonly string REQUEST_HEADER_KEY = "printerid";

        public enum TypeConnect
        {
            USB = 1,
            LAN = 2,
            Bluetooth = 3
        }
        public static readonly int[] WITH_PAPER = { 80, 58, 50, 40 };


        public enum PrintType
        {
            /// <summary>
            /// In hóa đơn
            /// </summary>
            Bill = 1,
            /// <summary>
            /// In tem
            /// </summary>
            Tem,
            /// <summary>
            /// In phiếu chế biến (Kitchen order ticket)
            /// </summary>
            Kot
        }

        public enum PrintTypeConnect
        {
            /// <summary>
            /// Usb
            /// </summary>
            Usb = 1,
            /// <summary>
            /// Lan
            /// </summary>
            Lan,
            /// <summary>
            /// Bluetooth
            /// </summary>
            Bluetooth,
            /// <summary>
            /// Trực tiếp
            /// </summary>
            Direct,
        }

        public enum printer_mode
        {
            /// <summary>
            /// ESC/POS
            /// </summary>
            EscPos = 1,
            /// <summary>
            /// ZPL
            /// </summary>
            ZPL,
            /// <summary>
            /// TSPL
            /// </summary>
            TSPL,
            /// <summary>
            /// ESC/POS GSv0
            /// </summary>
            EscGSv0
        }
    }
}
