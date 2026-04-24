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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace printer.Views.Controls
{
    /// <summary>
    /// Interaction logic for NotiControl.xaml
    /// </summary>
    public partial class NotiControl : UserControl
    {
        public NotiControl(string content)
        {
            InitializeComponent();
            txtContent.Text = content;
        }
    }
}
