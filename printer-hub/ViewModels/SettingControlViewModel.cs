using printer.Models;
using printer.Utilities;
using printer.Views.Controls;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace printer.ViewModels
{
    public class SettingControlViewModel : ViewModelBase
    {
        private Auth _auth;
        public Auth Auth
        {
            get => _auth;
            set
            {
                if (_auth != value)
                {
                    _auth = value;
                    OnPropertyChanged(nameof(Auth));
                    OnPropertyChanged(nameof(Tenant));
                }
            }
        }

        public Auth Tenant => Auth;

        private bool _isDialogOpen;
        public bool IsDialogOpen
        {
            get => _isDialogOpen;
            set
            {
                _isDialogOpen = value;
                OnPropertyChanged();
            }
        }

        private System.Windows.Controls.UserControl _dialogView;
        public System.Windows.Controls.UserControl DialogView
        {
            get => _dialogView;
            set
            {
                _dialogView = value;
                OnPropertyChanged();
            }
        }
        public async Task<Auth> UpdatePrintMethodAsync(bool isPrintByLongPolling)
        {
            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Add(CoreContant.REQUEST_HEADER_KEY, Auth.secret_key.Trim());
                httpClient.DefaultRequestHeaders.Add("Accept", "application/json");

                var request = new
                {
                    IsPrintByLongPolling = isPrintByLongPolling
                };
                var payload = System.Text.Json.JsonSerializer.Serialize(request);
                var jsonString = new StringContent(payload, Encoding.UTF8, "application/json");
                string apiUrl = $"{CoreContant.DOMAIN_FNB}/api/BillPrinterConfig/print-method";
                var response = await httpClient.PutAsync(apiUrl, jsonString);

                //Trường hợp bị lỗi
                if (!response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"Có lỗi trong quá trình cập nhật phương thức in. StatusCode: {response.StatusCode}, Response: {content}");
                    TrayIcon._notifyIcon.ShowBalloonTip(2000, "Thông báo", "Đã có lỗi xảy ra", ToolTipIcon.Warning);
                    return null;
                }

                TrayIcon._notifyIcon.ShowBalloonTip(2000, "Thông báo", "Đã thay đổi hình thức kết nối!", ToolTipIcon.Info);

                //Ghi đè lại token mới để lần sau đăng nhập 
                var jsonDataEncode = System.Text.Json.JsonSerializer.Serialize(_auth);
                var result = SecurityUtilities.EncodeString(jsonDataEncode, CoreContant.KEY_AUTHEN);
                _auth.secret_key = result;
                // Ghi lại key đã nhập để dùng lại sau
                string directoryPath = System.IO.Path.GetDirectoryName(CoreContant.FILE_AUTHEN_NAME); // Lấy đường dẫn thư mục

                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath); // Tạo thư mục nếu chưa tồn tại
                }

                File.WriteAllText(CoreContant.FILE_AUTHEN_NAME, result);

                return _auth;
            }              
        }

        public Action ShowLoadingAction { get; set; }
        public Action<string> HideLoadingAction { get; set; }
    }
}
