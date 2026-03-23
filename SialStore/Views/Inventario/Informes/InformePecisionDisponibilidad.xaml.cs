using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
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
using static SialStore.Views.Inventario.Informes.InformeDiferencias;

namespace SialStore.Views.Inventario.Informes
{
    /// <summary>
    /// Lógica de interacción para InformePecisionDisponibilidad.xaml
    /// </summary>
    public partial class InformePecisionDisponibilidad : Page
    {
        string Host = GlobalConfig.Host;
        int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;
        public InformePecisionDisponibilidad()
        {
            InitializeComponent();
            rbProductosConDiferencia.IsChecked = true;
        }
        private DiferenciaRequest CrearRequest()
        {
            return new DiferenciaRequest
            {
                codigolocal = LOCAL,
                tipoinforme = rbProductosConDiferencia.IsChecked == true ? "A" : "D"
            };
        }
        private async void btnConsultar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadingIndicatorPanel.Visibility = Visibility.Visible;

                var request = CrearRequest();
                string json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                string url = Host + "Inventarios/informediferencias";

                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", GlobalConfig.Token);

                    var response = await client.PostAsync(url, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Error del servidor: " + response.StatusCode);
                        return;
                    }

                    var jsonResult = await response.Content.ReadAsStringAsync();

                    // 1️⃣ Primero analizar el JSON base para leer "status" y "mensaje"
                    var baseResult = JsonConvert.DeserializeObject<RespuestaWS<object>>(jsonResult);

                    if (baseResult.status != "OK")
                    {
                        // Mostrar el mensaje de error del servidor
                        MessageBox.Show(baseResult.mensaje, "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 2️⃣ Si viene OK, ahora sí deserializar según el tipo de informe
                    if (request.tipoinforme == "A")
                    {
                        var result = JsonConvert.DeserializeObject<RespuestaWS<List<RespuestaAcumulado>>>(jsonResult);

                        dgPrecisionDisponibilidad.ItemsSource = result.data;
                    }
                    else
                    {
                        var result = JsonConvert.DeserializeObject<RespuestaWS<List<RespuestaDetallado>>>(jsonResult);
                        var data = result.data;

                        // Normalizar numéricos
                        foreach (var x in data)
                        {
                            x.cantidadrespaldo = Convert.ToDouble(x.cantidadrespaldo);
                            x.cantidadcontada = Convert.ToDouble(x.cantidadcontada);
                            x.diferencia = Convert.ToDouble(x.diferencia);
                            x.costo = Convert.ToDouble(x.costo);
                            x.precio = Convert.ToDouble(x.precio);
                        }

                        // Totales
                        var total = new RespuestaDetallado
                        {
                            codigointerno = "TOTAL",
                            nombreproducto = "",
                            codigobarra = "",
                            cantidadrespaldo = data.Sum(x => x.cantidadrespaldo),
                            cantidadcontada = data.Sum(x => x.cantidadcontada),
                            diferencia = data.Sum(x => x.diferencia),
                            costo = data.Sum(x => x.costo * x.cantidadrespaldo),
                            precio = data.Sum(x => x.precio * x.cantidadcontada),
                            codigocategoria = "",
                            EsTotal = true
                        };

                        data.Add(total);

                        dgPrecisionDisponibilidad.ItemsSource = data;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
            }


        }
        private void btn_ExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "InformeDiferencias.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                ExcelExporter.ExportDataGridToExcel(dgPrecisionDisponibilidad, dialog.FileName);
                MessageBox.Show("Archivo exportado correctamente.");
            }
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
}
