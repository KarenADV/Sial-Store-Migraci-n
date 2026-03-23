using System.Windows;

namespace SialStore
{
    public partial class PopupBarraView : Window
    {
        public string CodigoBarraIngresado { get; private set; }

        public PopupBarraView()
        {
            InitializeComponent();
            txtCodigoBarra.Focus();
        }

        private void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            EjecutarBusqueda();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
        private void EjecutarBusqueda()
        {
            if (string.IsNullOrWhiteSpace(txtCodigoBarra.Text))
            {
                MessageBox.Show("Debe ingresar un código de barra.", "Atención",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            CodigoBarraIngresado = txtCodigoBarra.Text.Trim();
            DialogResult = true;
            Close();
        }
        private void txtCodigoBarra_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                EjecutarBusqueda();
            }
        }
    }
}
