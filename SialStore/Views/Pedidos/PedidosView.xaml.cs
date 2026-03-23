using SialStore.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using ClosedXML.Excel;
using Microsoft.Win32;
using System.Linq;
using System.Globalization;

namespace SialStore
{
    public partial class PedidosView : Page
    {
        private readonly HttpClient client = new HttpClient();
        private int currentPage = 1;
        private const int pageSize = 50;
        private List<Pedido> allPedidos = new List<Pedido>();
        public string Host = GlobalConfig.Host;

        public PedidosView()
        {
            InitializeComponent();
            dpFechaDesde.SelectedDate = DateTime.Today;
            dpFechaHasta.SelectedDate = DateTime.Today;
            txtLocal.Focus();
        }
        private async void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // -------------------------------------------------------
                // VALIDACIÓN: evitar consulta si TODOS los filtros están vacíos
                // -------------------------------------------------------
                bool camposVacios = string.IsNullOrWhiteSpace(txtLocal.Text)
                                 && string.IsNullOrWhiteSpace(txtNumero.Text)
                                 && string.IsNullOrWhiteSpace(txtEstado.Text)
                                 && !dpFechaDesde.SelectedDate.HasValue
                                 && !dpFechaHasta.SelectedDate.HasValue;

                if (camposVacios)
                {
                    MessageBox.Show("Debe ingresar al menos un filtro para realizar la consulta.",
                                    "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                LoadingIndicatorPanel.Visibility = Visibility.Visible;

                var requestData = new Dictionary<string, object>();

                if (int.TryParse(txtLocal.Text, out int l)) requestData["local"] = l;
                if (int.TryParse(txtNumero.Text, out int n)) requestData["numero"] = n;
                if (int.TryParse(txtEstado.Text, out int es)) requestData["estado"] = es;

                if (dpFechaDesde.SelectedDate.HasValue)
                    requestData["fechadesde"] = dpFechaDesde.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                if (dpFechaHasta.SelectedDate.HasValue)
                    requestData["fechahasta"] = dpFechaHasta.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                string json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                HttpResponseMessage response = await client.PostAsync(
                   Host + "Pedidos/consulta", content);
                response.EnsureSuccessStatusCode();

                string result = await response.Content.ReadAsStringAsync();
                var pedidosResponse = JsonConvert.DeserializeObject<PedidosResponse>(result);

                if (pedidosResponse.status == "OK" && pedidosResponse.data != null)
                {
                    allPedidos = pedidosResponse.data;
                    LoadPage(1);

                    paginacionPanel.Visibility = Visibility.Visible;
                }
                else
                {
                    dgPedidos.ItemsSource = null;
                    MessageBox.Show("No se encontraron pedidos.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    paginacionPanel.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar pedidos: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btnExportarExcel.IsEnabled = true;
            }
        }


        private void LoadPage(int page)
        {
            if (allPedidos == null || !allPedidos.Any()) return;

            int totalPages = (int)Math.Ceiling((double)allPedidos.Count / pageSize);
            currentPage = Math.Min(Math.Max(page, 1), totalPages);

            var pageData = allPedidos.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();
            dgPedidos.ItemsSource = pageData;

            TxtPageInfo.Text = $"Página {currentPage} de {totalPages}";
            BtnPrevPage.IsEnabled = currentPage > 1;
            BtnNextPage.IsEnabled = currentPage < totalPages;
        }

        private void BtnPrevPage_Click(object sender, RoutedEventArgs e)
        {
            LoadPage(currentPage - 1);
        }

        private void BtnNextPage_Click(object sender, RoutedEventArgs e)
        {
            LoadPage(currentPage + 1);
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Usar TODOS los pedidos, no solo los visibles en la grilla
                var pedidos = allPedidos;
                if (pedidos == null || !pedidos.Any())
                {
                    MessageBox.Show("No hay pedidos para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = "Pedidos.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("Pedidos");

                        // Crear cabeceras automáticamente desde las propiedades
                        var propiedades = typeof(Pedido).GetProperties();
                        for (int i = 0; i < propiedades.Length; i++)
                        {
                            ws.Cell(1, i + 1).Value = propiedades[i].Name;
                        }

                        // Rellenar los datos
                        int fila = 2;
                        foreach (var p in pedidos)
                        {
                            for (int col = 0; col < propiedades.Length; col++)
                            {
                                object valor = propiedades[col].GetValue(p);
                                ws.Cell(fila, col + 1).Value = valor?.ToString() ?? "";
                            }
                            fila++;
                        }

                        ws.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Pedidos exportados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }

    public class PedidosResponse
    {
        public string status { get; set; }
        public List<Pedido> data { get; set; }
    }

    public class Pedido
    {
        public int nropeD_PH { get; set; }
        public string idcliE_PH { get; set; }
        public DateTime fecpeD_PH { get; set; }
        public DateTime fecenT_PH { get; set; }
        public int codpaG_PH { get; set; }
        public int aprO01_PH { get; set; }
        public DateTime? fecaP1_PH { get; set; }
        public int? aprO02_PH { get; set; }
        public DateTime? fecaP2_PH { get; set; }
        public int estadO_PH { get; set; }
        public string glosaestado_ph { get; set; }
        public int codloC_PH { get; set; }
        public string codveN_PH { get; set; }
        public int? nroorC_PH { get; set; }
        public string dirdeS_PH { get; set; }
        public string comdeS_PH { get; set; }
        public string ciudeS_PH { get; set; }
        public DateTime? fecexP_PH { get; set; }
        public string priorI_PH { get; set; }
        public DateTime? fecreG_PH { get; set; }
        public DateTime? fecmlS_PH { get; set; }
        public DateTime? fecdoC_PH { get; set; }
        public DateTime? fecreC_PH { get; set; }
        public int tipubI_PH { get; set; }
        public int origeN_PH { get; set; }
        public string glosatipo { get; set; }
        public string condicion_ph { get; set; }
        public string tipodespacho_ph { get; set; }
        public int bodega_ph { get; set; }
        public int empresa_ph { get; set; }
        public string ordcli_ph { get; set; }
        public int origenprecio_ph { get; set; }
        public int succli_ph { get; set; }
    }
}
