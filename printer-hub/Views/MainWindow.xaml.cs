using MaterialDesignThemes.Wpf;
using printer.ViewModels;
using printer.Views.Controls;
using System;
using System.CodeDom;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace printer.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainWindowViewModel _viewModel;
        private Auth auth;
        private PrinterListControl ptcBill;
        private PrinterListControl ptcTem;
        private PrinterListControl ptcCookBill;
        private SettingControl stcSetting;

        public MainWindow()
        {
            InitializeComponent();
            TrayIcon.SetupTrayIcon(this);
            _viewModel = new MainWindowViewModel();
            this.DataContext = _viewModel;
            InitializeControls();
        }

        public MainWindow(Auth auth)
        {
            InitializeComponent();
            TrayIcon.SetupTrayIcon(this);
            this.auth = auth;
            _viewModel = new MainWindowViewModel();
            this.DataContext = _viewModel;
            InitializeControls();
            stcSetting.SendData(auth);
            _viewModel.auth = auth;
            _viewModel.LogWriter = stcSetting.LogWriter;
        }

        private void InitializeControls()
        {
            ptcBill = new PrinterListControl();
            ptcTem = new PrinterListControl();
            ptcCookBill = new PrinterListControl();
            stcSetting = new SettingControl();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Set default content
            contentArea.Content = ptcBill;
            ptcBill.SendData(auth, (int)CoreContant.PrintType.Bill, this);
            
            string directoryPath = CoreContant.BRANCH_FOLDER.Replace("{branch_id}", this.auth.branch_id.ToString());
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
            _viewModel.InitializePrintPolling();          
        }

        private DialogSession _session;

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

        private void tcMainWindows_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // Removed
        }

        private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (contentArea == null)
            {
                return; // Ignore initial selection change before XAML fields are ready.
            }

            if (sender is ListBox listBox && listBox.SelectedIndex >= 0)
            {
                switch (listBox.SelectedIndex)
                {
                    case 0:
                        contentArea.Content = ptcBill;
                        ptcBill.SendData(auth, (int)CoreContant.PrintType.Bill, this);
                        _viewModel.CurrentViewTitle = "Hóa đơn";
                        break;
                    case 1:
                        contentArea.Content = ptcTem;
                        ptcTem.SendData(auth, (int)CoreContant.PrintType.Tem, this);
                        _viewModel.CurrentViewTitle = "Tem";
                        break;
                    case 2:
                        contentArea.Content = ptcCookBill;
                        ptcCookBill.SendData(auth, (int)CoreContant.PrintType.Kot, this);
                        _viewModel.CurrentViewTitle = "Phiếu chế biến";
                        break;
                    case 3:
                        contentArea.Content = stcSetting;
                        _viewModel.CurrentViewTitle = "Cấu hình";
                        break;
                }
            }
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Dừng polling khi đóng ứng dụng
            _viewModel?.StopPrintPolling();
        }
    }
}
