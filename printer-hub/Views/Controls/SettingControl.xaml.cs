using Microsoft.Win32;
using printer.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace printer.Views.Controls
{
    /// <summary>
    /// Interaction logic for SettingControl.xaml
    /// </summary>
    public partial class SettingControl : UserControl
    {
        private SettingControlViewModel _viewModel;
        public RichTextBox LogWriter { get; set; }
        public SettingControl()
        {
            InitializeComponent();
            LogWriter = rtbLogSocket;
        }
        public void SendData(Auth auth)
        {
            _viewModel = new SettingControlViewModel();
            _viewModel.Auth = auth;
            this.DataContext = _viewModel;
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            TrayIcon._notifyIcon.Visible = false;
            File.Delete(CoreContant.FILE_AUTHEN_NAME);
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Window parentWindow = Window.GetWindow(this);
            parentWindow.Close();
        }




        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            TrayIcon.ExitApplication();
        }



        private async void btnRunWithWindow_Click(object sender, RoutedEventArgs e)
        {
            string appName = "MonaPrinerHub"; // Tên tùy ý
            string exePath = System.Windows.Forms.Application.ExecutablePath;

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {

                    key.SetValue(appName, $"\"{exePath}\"");
                }

                MessageBox.Show("Đã bật khởi động cùng windows");
            }
            catch (Exception ex)
            {
                //MessageBox.Show("Không thể cấu hình tự khởi động:\n" + ex.Message);
            }
        }

        private void btnClearLog_Click(object sender, RoutedEventArgs e)
        {
            rtbLogSocket.Document.Blocks.Clear();
        }

        public void ShowLoading()
        {
            var content = new LoadingControl();
            Console.WriteLine("Show loading");
            _viewModel.DialogView = content;
            _viewModel.IsDialogOpen = true;
        }   
        public void ShowDialog(UserControl dialogContent)
        {
            _viewModel.DialogView = dialogContent;
            _viewModel.IsDialogOpen = true;
        }
        public async void HideLoading(string content)
        {
            if (!string.IsNullOrEmpty(content))
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _viewModel.DialogView = new NotiControl(content);
                });
                await Task.Delay(2000);
            }
            Console.WriteLine("close loading");
            _viewModel.IsDialogOpen = false;
        }

        #region Code cũ backup lại để nào cần thì lấy
        //private void tbbRunWithWindow_Checked(object sender, RoutedEventArgs e)
        //{
        //    string appName = "MonaPrinerHub"; // Tên tùy ý
        //    string exePath = System.Windows.Forms.Application.ExecutablePath;

        //    try
        //    {
        //        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
        //            @"Software\Microsoft\Windows\CurrentVersion\Run", true))
        //        {

        //            key.SetValue(appName, $"\"{exePath}\"");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        //MessageBox.Show("Không thể cấu hình tự khởi động:\n" + ex.Message);
        //    }

        //}

        //private void tbbRunWithWindow_Unchecked(object sender, RoutedEventArgs e)
        //{
        //    string appName = "MonaPrinerHub"; // Tên tùy ý
        //    string exePath = System.Windows.Forms.Application.ExecutablePath;

        //    try
        //    {
        //        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
        //            @"Software\Microsoft\Windows\CurrentVersion\Run", true))
        //        {

        //            key.DeleteValue(appName, false);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        //MessageBox.Show("Không thể cấu hình tự khởi động:\n" + ex.Message);
        //    }
        //}

        //private async void btnReConnectToSignalR_Click(object sender, RoutedEventArgs e)
        //{
        //    MainWindow mainWindow = (MainWindow)Window.GetWindow(this);
        //    await ((MainWindowViewModel)mainWindow.DataContext).ConnectSignalR();
        //}
        #endregion
    }
}
