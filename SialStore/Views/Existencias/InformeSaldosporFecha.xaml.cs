using ClosedXML.Excel;
using Microsoft.Win32;
using Newtonsoft.Json;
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

namespace SialStore.Views.Existencias
{
    /// <summary>
    /// Lógica de interacción para InformeSaldosporFecha.xaml
    /// </summary>
    public partial class InformeSaldosporFecha : Page
    {

        private readonly HttpClient _httpClient = new HttpClient();
        private List<SaldoViewModel> allSaldos = new List<SaldoViewModel>();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public InformeSaldosporFecha()
        {
            InitializeComponent();
        }

        private async void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            LoadingIndicatorPanel.Visibility = Visibility.Visible;
            dgSaldosFecha.ItemsSource = null;

            try
            {

                string url = Host + "Stock/saldotiendafecha";

                // Obtener la fecha seleccionada
                string fechaSeleccionada = dpFecha.SelectedDate.HasValue
                ? dpFecha.SelectedDate.Value.ToString("yyyyMMdd") // ejemplo: 20251101
                : DateTime.Today.ToString("yyyyMMdd"); // si no hay nada seleccionado

                object body;

                // 🔹 Si hay filtros seleccionados, los incluimos en el formato solicitado
                if (filtrosSeleccionados != null && filtrosSeleccionados.Any())
                {
                    body = new
                    {
                        filtros = filtrosSeleccionados,
                        fecha = fechaSeleccionada,
                        local = LOCAL
                    };
                }
                else
                {
                    // 🔹 Si no hay filtros, enviamos un cuerpo vacío con fecha igual
                    body = new
                    {
                        filtros = new Dictionary<string, List<string>>(),
                        fecha = fechaSeleccionada,
                        local = LOCAL
                    };
                }

                string jsonBody = JsonConvert.SerializeObject(body, Formatting.Indented);

                // Mostrar el JSON enviado (solo para ver qué se está mandando)
                


                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await _httpClient.PostAsync(url, content);
                response.EnsureSuccessStatusCode();

                string responseContent = await response.Content.ReadAsStringAsync();

                var wrapper = JsonConvert.DeserializeObject<StockResponseWrapper>(responseContent);

                if (wrapper?.rows != null && wrapper.rows.Count > 0)
                {
                    var resultado = new List<SaldoViewModel>();

                    foreach (var d in wrapper.rows)
                    {
                        resultado.Add(new SaldoViewModel
                        {
                            Local = d.codloc_ex,
                            SKU = d.codint_ma,
                            Descripcion = d.nomlar_ce,
                            CodBarra = d.codean_ce,
                            Saldo = d.dispon_ex
                        });
                    }

                    // Agregar fila de totales
                    decimal totalSaldos = resultado.Sum(x => x.Saldo);
                    resultado.Add(new SaldoViewModel
                    {
                        Local = "TOTAL GENERAL",
                        Saldo = (int)totalSaldos,
                        EsTotal = true
                    });

                    allSaldos = resultado;
                    dgSaldosFecha.ItemsSource = resultado;
                }
                else
                {
                    MessageBox.Show("No se encontraron datos.", "Información",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar datos:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btn_exportar.IsEnabled = true;
                btn_limpiar.IsEnabled = true;
            }
        }

        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (allSaldos == null || !allSaldos.Any())
                {
                    MessageBox.Show("No hay registros para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = "SaldosaFecha.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("Saldos");

                        // Encabezados
                        ws.Cell(1, 1).Value = "Local";
                        ws.Cell(1, 2).Value = "SKU";
                        ws.Cell(1, 3).Value = "Descripción";
                        ws.Cell(1, 4).Value = "Cod.Barra";
                        ws.Cell(1, 5).Value = "Saldo";

                        // Contenido
                        int fila = 2;
                        foreach (var s in allSaldos)
                        {
                            ws.Cell(fila, 1).Value = s.Local;
                            ws.Cell(fila, 2).Value = s.SKU;
                            ws.Cell(fila, 3).Value = s.Descripcion;
                            ws.Cell(fila, 4).Value = s.CodBarra;
                            ws.Cell(fila, 5).Value = s.Saldo;
                            fila++;
                        }

                        ws.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Saldos exportados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private Dictionary<string, List<string>> filtrosSeleccionados;
        private void BtnFiltros_Click(object sender, RoutedEventArgs e)
        {
            var ventanaFiltros = new FiltrosView
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };


            ventanaFiltros.FiltrosAplicados += filtros =>
            {
                filtrosSeleccionados = filtros; // Ya es Dictionary<string, List<string>>
                BtnConsultar_Click(null, null); // Reejecuta la consulta con filtros
            };
            ventanaFiltros.ShowDialog();
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            dgSaldosFecha.ItemsSource = null;
            btn_exportar.IsEnabled = false;
            btn_limpiar.IsEnabled = false;
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
    public class StockResponse
    {
        public string codint_ma { get; set; }
        public string clase_ma { get; set; }
        public string marca_ma { get; set; }
        public string genero_ma { get; set; }
        public string linea_ma { get; set; }
        public string nomlar_ce { get; set; }
        public string codean_ce { get; set; }
        public string temporada_ma { get; set; }
        public string temporada_comercial { get; set; }
        public string prenda_ma { get; set; }
        public string modelo_ma { get; set; }
        public string color_ma { get; set; }
        public string talnum_ma { get; set; }
        public decimal? precio_pl { get; set; }
        public string codloc_ex { get; set; }
        public string codint_ex { get; set; }
        public int dispon_ex { get; set; }
        public decimal costop_ex { get; set; }
        public int fulrec_ex { get; set; }
        public int fulvta_ex { get; set; }
    }
    public class StockResponseWrapper
    {
        public string status { get; set; }
        public List<StockResponse> rows { get; set; }
    }

    public class SaldoViewModel
    {
        public string Local { get; set; }
        public string SKU { get; set; }
        public string Descripcion { get; set; }
        public string CodBarra { get; set; }
        public int Saldo { get; set; }
        public bool EsTotal { get; set; } = false;
    }
}

