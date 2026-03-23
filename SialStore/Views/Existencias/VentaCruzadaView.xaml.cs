using SialStore.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SialStore
{
    public partial class VentaCruzadaView : Page
    {
        private readonly HttpClient client = new HttpClient();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public VentaCruzadaView()
        {
            InitializeComponent();
            BtnCancelar.IsEnabled = true;
        }

        private async void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // ✅ Validar fechas
                string fecini = dpFechaInicial.SelectedDate?.ToString("yyyyMMdd") ?? "";
                string fecfin = dpFechaFinal.SelectedDate?.ToString("yyyyMMdd") ?? "";

                if (string.IsNullOrEmpty(fecini) || string.IsNullOrEmpty(fecfin))
                {
                    MessageBox.Show("Debes seleccionar fecha inicial y final.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // ✅ Preparar datos
                var data = new
                {
                    fecini,
                    fecfin,
                    local = LOCAL,
                    origendespacho = "O" // 🟢 Origen despacho correcto
                };

                string json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // ✅ Limpiar headers previos y agregar token correctamente
                client.DefaultRequestHeaders.Clear();

                string token = GlobalConfig.Token;
                if (!string.IsNullOrWhiteSpace(token))
                {
                    // Asegurar que tenga el formato correcto
                    if (!token.StartsWith("Bearer "))
                        token = "Bearer " + token;
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Replace("Bearer ", ""));
                }
                else
                {
                    MessageBox.Show("Token no encontrado. Debes iniciar sesión nuevamente.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // ✅ URL del servicio
                string url = Host + "Pedidos/ventascruzadas";

                // ✅ Enviar petición
                var response = await client.PostAsync(url, content);

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error al consultar datos ({response.StatusCode}).", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // ✅ Procesar respuesta
                string result = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonConvert.DeserializeObject<VentaCruzadaResponse>(result);

                if (apiResponse?.status == "OK" && apiResponse.data != null && apiResponse.data.Count > 0)
                {
                    // 🔹 Transformar los datos para mostrar nombres amigables en la grilla
                    var lista = new List<VentaCruzadaItem>();
                    foreach (var item in apiResponse.data)
                    {
                        lista.Add(new VentaCruzadaItem
                        {
                            Folio = item.folio.ToString(),
                            LocalVenta = item.nlocal.ToString(),
                            FechaVenta = FormatearFecha(item.fecmov),
                            TipoDocumento = item.tipdoc,
                            NroTransaccion = item.transac.ToString(),
                            Estado = TraducirEstado(item.estado),
                            PIN = item.pin
                        });
                    }

                    dgPrincipal.ItemsSource = lista;
                }
                else
                {
                    dgPrincipal.ItemsSource = null;
                    MessageBox.Show("No se encontraron registros en el rango de fechas indicado.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al consultar ventas cruzadas: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string FormatearFecha(long fecha)
        {
            try
            {
                string fechaStr = fecha.ToString();
                if (fechaStr.Length == 8)
                    return $"{fechaStr.Substring(6, 2)}/{fechaStr.Substring(4, 2)}/{fechaStr.Substring(0, 4)}";
            }
            catch { }
            return string.Empty;
        }

        private static string TraducirEstado(int estado)
        {
            return estado switch
            {
                1 => "Pendiente",
                2 => "Procesado",
                3 => "Emitido",
                _ => "Desconocido"
            };
        }

        private void BtnExportar_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Exportar a Excel aún no implementado.");
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            dpFechaInicial.SelectedDate = null;
            dpFechaFinal.SelectedDate = null;
            dgPrincipal.ItemsSource = null;
            dgDetalle.ItemsSource = null;
            dgGuias.ItemsSource = null;
        }

        private void BtnProcesar_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Procesar aún no implementado.");
        }

        private void BtnEmitirGuia_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Emisión de guía aún no implementada.");
        }

        private void dgInformacion_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
        }
    }

    // ✅ Clases auxiliares
    public class VentaCruzadaResponse
    {
        public string status { get; set; }
        public List<VentaCruzada> data { get; set; }
    }

    public class VentaCruzada
    {
        public int folio { get; set; }
        public int nlocal { get; set; }
        public long fecmov { get; set; }
        public string tipdoc { get; set; }
        public int nrodoc { get; set; }
        public int terminal { get; set; }
        public int transac { get; set; }
        public int estado { get; set; }
        public string pin { get; set; }
        public string registro { get; set; }
        public int localDespacha { get; set; }
        public int pedido { get; set; }
        public int aprobado { get; set; }
    }

    // 🔹 Clase para mostrar datos en la grilla
    public class VentaCruzadaItem
    {
        public string Folio { get; set; }
        public string LocalVenta { get; set; }
        public string FechaVenta { get; set; }
        public string TipoDocumento { get; set; }
        public string NroTransaccion { get; set; }
        public string Estado { get; set; }
        public string PIN { get; set; }
    }
}
