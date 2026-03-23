using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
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
    /// Lógica de interacción para CierreInventario.xaml
    /// </summary>
    public partial class CierreInventario : Page
    {
        private readonly HttpClient client = new HttpClient();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;
        public CierreInventario()
        {
            InitializeComponent();
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private async void btnProcesar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string url = $"{Host}Inventarios/cerrarinventario";

                var data = new
                {
                    codigolocal = GlobalConfig.Local,
                    usuario = GlobalConfig.User ?? "SIAL" 
                };

                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var client = new HttpClient();
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", Token);

                var response = await client.PostAsync(url, content);
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error al cerrar inventario:\n" + result,
                                    "Error",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show("Inventario cerrado correctamente",
                                "Éxito",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de comunicación: " + ex.Message);
            }
        }
    }
}
