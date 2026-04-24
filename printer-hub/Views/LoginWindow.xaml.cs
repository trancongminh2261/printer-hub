using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace printer.Views
{
    /// <summary>
    /// Interaction logic for LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            
            if (File.Exists(CoreContant.FILE_AUTHEN_NAME))
            {
                try
                {
                    string loginCodeFromFile = File.ReadAllText(CoreContant.FILE_AUTHEN_NAME);
                    var decodeSecretKey = SecurityUtilities.DecodeString(loginCodeFromFile, CoreContant.KEY_AUTHEN);

                    var auth = JsonSerializer.Deserialize<Auth>(decodeSecretKey);
                    auth.secret_key = loginCodeFromFile;
                    MainWindow main = new MainWindow(auth);
                    main.Show();
                    this.Hide();
                }
                catch
                {
                    File.Delete(CoreContant.FILE_AUTHEN_NAME);
                }
            }
        }

        private void btnPaste_Click(object sender, RoutedEventArgs e)
        {
            string clipboardText = System.Windows.Forms.Clipboard.GetText();
            txtLoginCode.Text = clipboardText;
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                tbError.Text = "";
                // Giải mã chuỗi secret key
                var decodeSecretKey = SecurityUtilities.DecodeString(txtLoginCode.Text, CoreContant.KEY_AUTHEN);

                var auth = JsonSerializer.Deserialize<Auth>(decodeSecretKey);
                auth.secret_key = txtLoginCode.Text;
                // Ghi lại key đã nhập để dùng lại sau
                string directoryPath = System.IO.Path.GetDirectoryName(CoreContant.FILE_AUTHEN_NAME); // Lấy đường dẫn thư mục

                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath); // Tạo thư mục nếu chưa tồn tại
                }

                File.WriteAllText(CoreContant.FILE_AUTHEN_NAME, txtLoginCode.Text);

                // Mở form HomePage và ẩn form hiện tại
                MainWindow main = new MainWindow(auth);
                main.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                tbError.Text = "Secret key không đúng hoặc bị lỗi";
            }
        }
    }
}
