using printer.Utilities;
using printer.Views;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows;

namespace printer
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private Mutex _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {

            UriProtocolRegistrar.EnsureProtocolRegistered("printer");

            const string mutexName = "printer_b24ec774-454a-48a1-a492-0e200919b5d3";
            bool createdNew;

            _mutex = new Mutex(true, mutexName, out createdNew);


            if (e.Args.Length > 0)
            {
                // Có URI → đóng instance cũ để mình chạy
                string uri = e.Args[0];
                if (ProcessSingleDeepLink(uri))
                {
                    ClosePreviousInstance();
                }
                else
                {
                    Shutdown();
                    return;
                }
            }
            else
            {
                if (!createdNew)
                {
                    // Không có URI → instance này là dư thừa
                    MessageBox.Show("Ứng dụng đã được khởi động trước đó.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    Shutdown();
                    return;
                }
            }

            base.OnStartup(e);

        }

        private static bool ProcessSingleDeepLink(string deepLink)
        {
            if (string.IsNullOrEmpty(deepLink))
                return false;

            Uri uri = new Uri(deepLink);
            if (uri.Host.ToLower() != "action")
                return false;

            string path = uri.AbsolutePath.TrimStart('/').ToLower();
            if (!path.ToLower().Contains("open"))
                return false;
            var queryParams = HttpUtility.ParseQueryString(uri.Query);
            var code = queryParams["code"];

            if (string.IsNullOrEmpty(code))
            {
                return true;
            }

            try
            {
                var decodeSecretKey = SecurityUtilities.DecodeString(code, CoreContant.KEY_AUTHEN);
                File.WriteAllText(CoreContant.FILE_AUTHEN_NAME, code);
            }
            catch
            {
               
                return false;
            }
            return true;
        }


        private void ClosePreviousInstance()
        {
            string currentProcessName = Process.GetCurrentProcess().ProcessName;
            int currentId = Process.GetCurrentProcess().Id;

            var otherInstances = Process.GetProcessesByName(currentProcessName)
                                        .Where(p => p.Id != currentId);

            foreach (var proc in otherInstances)
            {
                try
                {
                    proc.Kill(); // Hoặc SendMessage nếu muốn graceful
                    proc.WaitForExit(3000);
                }
                catch
                {
                    // Không sao, có thể process đã thoát
                }
            }
        }
    }
}
