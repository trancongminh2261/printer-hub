using MonaPrinterHub.Models;
using printer.Models;
using printer.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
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
    /// Interaction logic for PrinterListControl.xaml
    /// </summary>
    public partial class PrinterListControl : UserControl
    {
        private PrinterListControlViewModel _viewModel;
        private MainWindow _mainWindow;
        public PrinterListControl()
        {
            InitializeComponent();
        }

        public void SendData(Auth auth, int PrinterMode, MainWindow mainWindow)
        {
            if (_viewModel == null)
            {
                _viewModel = new PrinterListControlViewModel();
                _viewModel.Auth = auth;
                _viewModel.PrinterMode = PrinterMode;
                this.DataContext = _viewModel;
                _viewModel.ShowLoadingAction = () => mainWindow.ShowLoading();
                _viewModel.HideLoadingAction = (string content) => mainWindow.HideLoading(content);
            }
            _viewModel.GetData();
            _mainWindow = mainWindow;
        }

        private void btnTestPrinter_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null)
            {
                // Lấy object của dòng tương ứng
                var rowData = button.DataContext;

                // Ép kiểu về class tương ứng nếu biết
                var item = rowData as PrinterDevice;
                if (item != null)
                {
                    _viewModel.PrintTest(item);
                }
            }
        }

        private async void btnScanPrinter_Click(object sender, RoutedEventArgs e)
        {
            await _viewModel.ScanPrinter();
        }

        private void btnCreateNewLanDevice_Click(object sender, RoutedEventArgs e)
        {
            CreateNewLANDeviceWindow createNewLANDeviceWindow = new CreateNewLANDeviceWindow();
            if (createNewLANDeviceWindow.ShowDialog()??false)
            {
                _viewModel.AddLanDevice(createNewLANDeviceWindow.IpAddress);
            }
        }


        private void tbtis_active_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as ToggleButton;
            if (button != null)
            {
                // Lấy object của dòng tương ứng
                var rowData = button.DataContext;

                // Ép kiểu về class tương ứng nếu biết
                var item = rowData as PrinterDevice;
                if (item != null )
                {
                    Console.Write($"is_active: {item}");
                    _viewModel.UpdatePrinter(item);
                }
            }
        }

        private void tbtis_color_inversion_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as ToggleButton;
            if (button != null)
            {
                // Lấy object của dòng tương ứng
                var rowData = button.DataContext;

                // Ép kiểu về class tương ứng nếu biết
                var item = rowData as PrinterDevice;
                if (item != null)
                {
                    Console.Write($"is_color_inversion: {item}");
                    _viewModel.UpdatePrinter(item);
                }
            }
        }

        private void cbbPrinterMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count == 1 && e.RemovedItems.Count == 1)
            {
                var comboBox = sender as ComboBox;
                if (comboBox != null)
                {
                    // Nếu ComboBox nằm trong DataGrid dòng nào đó, bạn có thể lấy DataContext dòng đó:
                    var rowData = comboBox?.DataContext;

                    // Ví dụ nếu mỗi dòng là một Printer:
                    var item = rowData as PrinterDevice;
                    if (item != null)
                    {
                        Console.Write($"PrinterMode: {item}");
                        _viewModel.UpdatePrinter(item);
                    }
                }
            }
        }

        private void cbbpaper_size_width_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count == 1 && e.RemovedItems.Count == 1)
            {
                var comboBox = sender as ComboBox;
                if (comboBox != null)
                {
                    // Nếu ComboBox nằm trong DataGrid dòng nào đó, bạn có thể lấy DataContext dòng đó:
                    var rowData = comboBox?.DataContext;

                    // Ví dụ nếu mỗi dòng là một Printer:
                    var item = rowData as PrinterDevice;
                    if (item != null)
                    {
                        Console.Write($"paper_size_width: {item}");
                        _viewModel.UpdatePrinter(item);
                    }
                }
            }
        }

        private void btnRemove_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null)
            {
                // Lấy object của dòng tương ứng
                var rowData = button.DataContext;

                // Ép kiểu về class tương ứng nếu biết
                var item = rowData as PrinterDevice;
                if (item != null)
                {
                    Console.Write($"Remove: {item}");
                    _viewModel.RemovePrinter(item);
                }
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.GetData();
        }

        private void cbbCounter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count == 1 && e.RemovedItems.Count == 1)
            {
                var comboBox = sender as ComboBox;
                if (comboBox != null)
                {
                    // Nếu ComboBox nằm trong DataGrid dòng nào đó, bạn có thể lấy DataContext dòng đó:
                    var rowData = comboBox?.DataContext;

                    // Ví dụ nếu mỗi dòng là một Printer:
                    var item = rowData as PrinterDevice;
                    if (item != null)
                    {
                        Console.Write($"Counter: {item}");
                        _viewModel.UpdatePrinter(item);
                    }
                }
            }
        }

        private void tbtis_open_cash_drawer_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as ToggleButton;
            if (button != null)
            {
                // Lấy object của dòng tương ứng
                var rowData = button.DataContext;

                // Ép kiểu về class tương ứng nếu biết
                var item = rowData as PrinterDevice;
                if (item != null)
                {
                    Console.Write($"is_open_cash_drawer: {item}");
                    _viewModel.UpdatePrinter(item);
                }
            }
        }
    }
}
