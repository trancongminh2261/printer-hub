using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace printer.Utilities
{
    public static class UriProtocolRegistrar
    {
        /// <summary>
        /// Kiểm tra protocol đã đăng ký chưa dưới HKEY_CURRENT_USER\Software\Classes
        /// </summary>
        public static bool IsProtocolRegistered(string protocolName)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{protocolName}"))
            {
                return key != null;
            }
        }

        /// <summary>
        /// Đăng ký protocol nếu chưa có. Không yêu cầu quyền admin.
        /// </summary>
        public static void EnsureProtocolRegistered(string protocolName, string applicationPath = null)
        {
            // Nếu đã đăng ký rồi thì hủy đăng ký cũ và dăng ký lại mới
            if (IsProtocolRegistered(protocolName))
            {
                Registry.ClassesRoot.DeleteSubKeyTree(protocolName);
                Debug.WriteLine($"Đã hủy đăng ký protocol \"{protocolName}\" thành công.");
                /*Debug.WriteLine($"Protocol \"{protocolName}\" đã tồn tại, không cần đăng ký lại.");
                return;*/
            }

            if (string.IsNullOrWhiteSpace(applicationPath))
            {
                applicationPath = Process.GetCurrentProcess().MainModule.FileName;
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{protocolName}"))
                {
                    key.SetValue("", $"URL:{protocolName} Protocol");
                    key.SetValue("URL Protocol", "");

                    using (RegistryKey iconKey = key.CreateSubKey("DefaultIcon"))
                    {
                        iconKey?.SetValue("", $"\"{applicationPath}\",1");
                    }

                    using (RegistryKey commandKey = key.CreateSubKey(@"shell\open\command"))
                    {
                        commandKey?.SetValue("", $"\"{applicationPath}\" \"%1\"");
                    }
                }

                Debug.WriteLine($"Đăng ký protocol \"{protocolName}\" thành công.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Lỗi khi đăng ký protocol: " + ex.Message);
            }
        }
    }
}
