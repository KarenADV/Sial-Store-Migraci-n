using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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

namespace SialStore.Views.Inventario.Informes
{
    /// <summary>
    /// Lógica de interacción para InformeSaldosRespaldados.xaml
    /// </summary>
    public partial class InformeSaldosRespaldados : Page
    {
        string Host = GlobalConfig.Host;
        int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;
        public class ProductoRespaldo
        {
            public string SKU { get; set; }              // <- codigointerno
            public string CodigoBarra { get; set; }      // <- codigobarra
            public string Descripcion { get; set; }      // <- nombreproducto
            public int Respaldo { get; set; }            // <- saldocespaldo
        }

        public class ApiResponse
        {
            public string status { get; set; }
            public string mensaje { get; set; }
            public List<ProductoRespaldoRaw> data { get; set; }
        }

        public class ProductoRespaldoRaw
        {
            public string codigointerno { get; set; }
            public string nombreproducto { get; set; }
            public string codigobarra { get; set; }
            public int saldorespaldo { get; set; }
            public double costorespaldo { get; set; }
            public double preciorespaldo { get; set; }
        }

        public InformeSaldosRespaldados()
        {
            InitializeComponent();
        }

        private async void btnConsultar_Click(object sender, RoutedEventArgs e)
        {
            LoadingIndicatorPanel.Visibility = Visibility.Visible;
            dgSaldosFecha.ItemsSource = null;

            try
            {
                string url = $"{Host}Inventarios/consultarrespaldo";

                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token);

                    var infosend = new
                    {
                        codigolocal = LOCAL,
                        codigobodega = BODEGA
                    };

                    string json = JsonSerializer.Serialize(infosend);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(url, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show($"Error al consultar API: {response.StatusCode}",
                                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    var result = JsonSerializer.Deserialize<ApiResponse>(jsonResponse, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    if (result == null)
                    {
                        MessageBox.Show("Respuesta inválida del servidor.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (result.status == "OK" && result.data != null && result.data.Count > 0)
                    {
                        var lista = result.data.Select(x => new ProductoRespaldo
                        {
                            SKU = x.codigointerno,
                            CodigoBarra = x.codigobarra,
                            Descripcion = x.nombreproducto,
                            Respaldo = x.saldorespaldo
                        }).ToList();

                        dgSaldosFecha.ItemsSource = lista;
                        btn_ExportarExcel.IsEnabled = true;
                    }
                    else
                    {
                        MessageBox.Show(result.mensaje ?? "No se encontraron registros.",
                                        "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar API:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
           
                
            }
        
        }



        private void btn_ExportarExcel_Click(object sender, RoutedEventArgs e)
        {

        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
}
