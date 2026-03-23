using DocumentFormat.OpenXml.Office2010.ExcelAc;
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

namespace SialStore.Views.Inventario
{
    /// <summary>
    /// Lógica de interacción para ConsultaInventarioView.xaml
    /// </summary>
    public partial class ConsultaInventarioView : Page
    {
        public class InventarioViewModel
        {
            public string Fecha { get; set; }
            public int NumeroInventario { get; set; }
            public int ItemResp { get; set; }
            public int UnidResp { get; set; }
            public int ItemCont { get; set; }
            public int UnidCont { get; set; }
            public string Precision { get; set; }
            public int DifItems { get; set; }
        }

        public class InventarioAPIResponse
        {
            public int codloc_In { get; set; }
            public int numero_In { get; set; }
            public int fecha_In { get; set; }
            public int itemrsp_In { get; set; }
            public int unidrsp_In { get; set; }
            public int itemcont_In { get; set; }
            public int unidcont_In { get; set; }
            public int precision_In { get; set; }
            public int clasif_In { get; set; }
            public int estado_Env { get; set; }
            public int cierre_In { get; set; }
            public object fecharsdo { get; set; }
            public object codbod_In { get; set; }
        }
        public ConsultaInventarioView()
        {
            InitializeComponent();
        }
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            dpDesde.SelectedDate = DateTime.Today;
            dpHasta.SelectedDate = DateTime.Today;
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private async void btnConsultar_Click(object sender, RoutedEventArgs e)
        {
            if (dpDesde.SelectedDate == null || dpHasta.SelectedDate == null)
            {
                MessageBox.Show("Debe seleccionar ambas fechas.");
                return;
            }

            if (dpDesde.SelectedDate > dpHasta.SelectedDate)
            {
                MessageBox.Show("La fecha inicial no puede ser mayor que la fecha final.");
                return;
            }

            LoadingIndicatorPanel.Visibility = Visibility.Visible;
            dgSaldos.ItemsSource = null;

            try
            {
                int fechaInicial = int.Parse(dpDesde.SelectedDate.Value.ToString("yyyyMMdd"));
                int fechaFinal = int.Parse(dpHasta.SelectedDate.Value.ToString("yyyyMMdd"));

                var request = new
                {
                    fechainicial = fechaInicial,
                    fechafinal = fechaFinal
                };

                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", GlobalConfig.Token);

                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    string url = GlobalConfig.Host + "Inventarios/consultarinventarios";
                    var response = await client.PostAsync(url, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Error del servidor: " + response.StatusCode);
                        return;
                    }

                    var jsonResult = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(jsonResult))
                    {
                        MessageBox.Show("El servicio no devolvió datos.");
                        return;
                    }

                    var data = Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<InventarioAPIResponse>>(jsonResult);

                    if (data == null || data.Count == 0)
                    {
                        MessageBox.Show("No se encontraron inventarios en el rango indicado.");
                        return;
                    }

                    var list = data.Select(x => new InventarioViewModel
                    {
                        Fecha = FormatearFecha(x.fecha_In),
                        NumeroInventario = x.numero_In,
                        ItemResp = x.itemrsp_In,
                        UnidResp = x.unidrsp_In,
                        ItemCont = x.itemcont_In,
                        UnidCont = x.unidcont_In,
                        Precision = x.precision_In.ToString() + "%",
                        DifItems = x.itemrsp_In - x.itemcont_In
                    }).ToList();

                    dgSaldos.ItemsSource = list;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btn_limpiar.IsEnabled = true;
            }
        }

        private string FormatearFecha(int fecha)
        {
            return DateTime.ParseExact(fecha.ToString(), "yyyyMMdd", null)
                           .ToString("dd/MM/yyyy");
        }

        private void btn_limpiar_Click(object sender, RoutedEventArgs e)
        {
            dgSaldos.ItemsSource = null;
            btn_limpiar.IsEnabled = false;
        }
    }
}
