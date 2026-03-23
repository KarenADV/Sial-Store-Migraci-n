using SialStore.Helpers;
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

namespace SialStore.Views.Inventario
{
    /// <summary>
    /// Lógica de interacción para GeneracionArchivoParaCapturador.xaml
    /// </summary>
    public partial class GeneracionArchivoParaCapturador : Page
    {
        public GeneracionArchivoParaCapturador()
        {
            InitializeComponent();
        }
        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
}
