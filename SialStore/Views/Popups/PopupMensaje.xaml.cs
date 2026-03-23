using System.Windows;

namespace SialStore
{
    public partial class PopupMensaje : Window
    {
        public PopupMensaje(string mensaje)
        {
            InitializeComponent(); // Esto existe ahora porque el XAML está correctamente vinculado
            txtMensaje.Text = mensaje; // txtMensaje también existe
        }

        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
