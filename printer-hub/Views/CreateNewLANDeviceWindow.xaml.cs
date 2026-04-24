using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace printer.Views
{
    /// <summary>
    /// Interaction logic for CreateNewLANDeviceWindow.xaml
    /// </summary>
    public partial class CreateNewLANDeviceWindow : Window
    {
        public string IpAddress => txtIp.Text;
        public CreateNewLANDeviceWindow()
        {
            InitializeComponent();
        }

        private void btnCreate_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }

        private void txtIp_TextChanged(object sender, TextChangedEventArgs e)
        {
            if(txtIp.Text.Length >= 11)
            {
                btnCreate.IsEnabled = true;
            }
            else
            {
                btnCreate.IsEnabled = false;
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            txtIp.Focus();
        }
    }
}
