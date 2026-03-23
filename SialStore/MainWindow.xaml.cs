using DocumentFormat.OpenXml.Bibliography;
using SialStore;
using SialStore.Helpers;
using SialStore.Views;
using SialStore.Views.Existencias;
using SialStore.Views.Inventario;
using SialStore.Views.Inventario.Informes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;


namespace SialStore
{
    public partial class MainWindow : Window
    {

        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public string _KEYSISTEM = GlobalConfig.KeySistema;
 
        public MainWindow()
        {
            InitializeComponent();
            // Asignamos el ViewModel como DataContext
            this.DataContext = new DashboardViewModel();
            btn_inicio.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        }
        private void MarcarBotonActivo(Button botonActivo)
        {
            // Obtiene la ventana principal (nivel raíz)
            var mainWindow = Application.Current.MainWindow;

            if (mainWindow == null)
                return;

            // Recorre todos los botones de la ventana
            foreach (var button in FindVisualChildren<Button>(mainWindow))
            {
                // Quita el estado activo de todos los botones
                button.Tag = null;
            }

            // Marca el botón actual como activo
            botonActivo.Tag = "Active";
        }

        /// <summary>
        /// Método auxiliar recursivo para obtener todos los elementos de un tipo dentro del árbol visual.
        /// </summary>
        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null)
                yield break;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                var child = VisualTreeHelper.GetChild(depObj, i);
                if (child is T t)
                    yield return t;

                foreach (var childOfChild in FindVisualChildren<T>(child))
                    yield return childOfChild;
            }
        }

        private void MainContentFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {

        }
        private void Clientes_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new ClientesView());
        }

        private void Vendedores_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new VendedoresView());
        }

        private void Locales_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new LocalesView());
        }

        private void FormasPago_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new FpagosView());
        }

        private void Productos_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new ProductosView());
        }

        private void Producto_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new UnProductoView());
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new SialStore.Views.TerminalPOS());
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new PedidosView());
        }

        private void Button_Click_3(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new ConsultaSaldosView());
        }

        private void Button_Click_4(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new ConsultaMovimientoDeUnProductoView());
        }

        private void Button_Click_5(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InfStockNegativos());
        }

        private void Button_Click_6(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformeSaldosporFecha());
        }

        private void Button_Click_VentaCruzada(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new VentaCruzadaView());
        }

        private void Button_Click_Mermas(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new MantenedorMermasView());
        }
        private void Button_InformeSaldos(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformeSaldosRespaldados());
        }
        private void Button_InformeFolios(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformeFoliosEnInventario());
        }
        private void Button_InformeDiferencias(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformeDiferencias());
        }
        private void Button_InfTomaInventarios(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformeRevisionDeTomaDeInventario());
        }
        private void Button_InfPrecisionDisponibilidad(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new InformePecisionDisponibilidad());
        }
        private void Button_RespaldoSaldos(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new RespaldoSaldosPorSeleccion());
        }
        private void Button_ArchivoCapturador(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new GeneracionArchivoParaCapturador());
        }
        private void Button_FormTomaInventario(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new IngresoFormularioTomaInventario());
        }
        private void Button_CargaInventario(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new CargaArchivoInventario());
        }
        private void Button_AjustesSegunRecuento(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new AjusteValeSegunRecuento());
        }
        private void Button_DifEntreInventarios(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new DiferenciaEntreInventarios());
        }
        private void Button_ConsultaInventario(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new ConsultaInventarioView());
        }
        private void Button_CierreInventario(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new CierreInventario());
        }

        private void btn_inicio_Click(object sender, RoutedEventArgs e)
        {
            MarcarBotonActivo(sender as Button);
            MainContentFrame.Navigate(new Inicio());
        }
    }
}

