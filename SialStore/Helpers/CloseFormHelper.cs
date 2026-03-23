using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SialStore.Helpers
{
    class CloseFormHelper
    {
        public static void CerrarPagina()
        {
            var mainWindow = Application.Current.MainWindow as MainWindow;
            var frame = mainWindow?.FindName("MainContentFrame") as Frame;

            if (frame == null)
                return;

            if (frame.CanGoBack)
            {
                frame.GoBack();
            }
            else
            {
                frame.Content = null;
            }
        }
    }
}
