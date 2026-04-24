using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows;
using System.IO;
using Application = System.Windows.Application;
using System.Drawing;

namespace printer.Views.Controls
{
    public class TrayIcon
    {
        public static NotifyIcon _notifyIcon;
        public static void SetupTrayIcon(Window parent)
        {
            Stream iconStream = Application.GetResourceStream(
        new Uri("pack://application:,,,/Images/main_icon.ico")).Stream;
            _notifyIcon = new NotifyIcon
            {
                Icon = new Icon(iconStream), // Đường dẫn đến icon
                Visible = true,
                Text = "Ứng dụng của bạn"
            };

            Stream stream = Application.GetResourceStream(new Uri("pack://application:,,,/Images/exit.png")).Stream;
            Image imgExit = Image.FromStream(stream);
            stream = Application.GetResourceStream(new Uri("pack://application:,,,/Images/show.png")).Stream;
            Image imgShow = Image.FromStream(stream);
            // Gắn menu chuột phải
            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Hiện cửa sổ", imgShow, (s, e) => ShowMainWindow(parent));
            contextMenu.Items.Add("Thoát", imgExit, (s, e) => ExitApplication());

            _notifyIcon.ContextMenuStrip = contextMenu;

            // Nhấn đúp để mở lại app
            _notifyIcon.DoubleClick += (s, e) => ShowMainWindow(parent);
        }

        private static void ShowMainWindow(Window parent)
        {
            parent.Show();
            parent.WindowState = WindowState.Normal;
            parent.Activate();
        }

        public static void ExitApplication()
        {
            _notifyIcon.Visible = false;
            System.Windows.Application.Current.Shutdown();
        }

    }
}
