using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace printer
{
    public class Auth
    {
        /// <summary>
        /// Tên quán
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// Id người đăng nhập
        /// </summary>
        public int? account_id { get; set; }
        /// <summary>
        /// Họ tên người đăng nhập
        /// </summary>
        public string full_name { get; set; }
        /// <summary>
        /// Id chi nhánh
        /// </summary>
        public int? branch_id { get; set; }
        /// <summary>
        /// Tên chi nhánh
        /// </summary>
        public string branch_name { get; set; }
        /// <summary>
        /// Mã đăng nhập
        /// </summary>
        public string secret_key { get; set; }

        // PascalCase properties for UI binding only
        /// <summary>
        /// Tên quán (PascalCase for XAML binding)
        /// </summary>
        public string Name => name;

        /// <summary>
        /// Họ tên người đăng nhập (PascalCase for XAML binding)
        /// </summary>
        public string FullName => full_name;

        /// <summary>
        /// Tên chi nhánh (PascalCase for XAML binding)
        /// </summary>
        public string BranchName => branch_name;

        /// <summary>
        /// Tên người dùng/Tài khoản (PascalCase for XAML binding)
        /// </summary>
        public string Username => full_name;
    }
}
