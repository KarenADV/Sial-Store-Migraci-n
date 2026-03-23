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
    public partial class MantenedorMermasView : Page
    {
        private readonly HttpClient client = new HttpClient();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public MantenedorMermasView()
        {
            InitializeComponent();
            CargarTiposMerma();
            CargarMermas();
            txtCodigoInterno.Focus();
        }

        private async void CargarTiposMerma()
        {
            try
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var content = new StringContent("", Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{Host}Stock/tiposmerma", content);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();

                var result = JsonConvert.DeserializeObject<TipoMermaResponse>(json);

                cmbTipo.ItemsSource = result.data;
                cmbTipo.DisplayMemberPath = "nombremerma";
                cmbTipo.SelectedValuePath = "tipomerma";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar tipos de merma: {ex.Message}");
            }
        }


        private async void CargarMermas()
        {
            try
            {
                var body = new { id = LOCAL };
                var json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await client.PostAsync($"{Host}Stock/consultarmermas", content);
                response.EnsureSuccessStatusCode();

                string responseText = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<List<MermaResponse>>(responseText);

                dgMermas.ItemsSource = data;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar mermas: {ex.Message}");
            }
        }


        private async void BtnAyudaDescripcion_Click(object sender, RoutedEventArgs e)
        {
            var ayuda = new AyudaDescripcionView(GlobalConfig.Token);
            if (ayuda.ShowDialog() == true && ayuda.ProductoSeleccionado != null)
            {
                txtCodigoInterno.Text = ayuda.ProductoSeleccionado.codigointerno.ToString();
                await ConsultarStock(ayuda.ProductoSeleccionado.codigointerno);
            }
        }


        private async void BtnAyudaModeloColor_Click(object sender, RoutedEventArgs e)
        {
            var ayuda = new AyudaModeloView(GlobalConfig.Token);
            if (ayuda.ShowDialog() == true && ayuda.ProductoSeleccionado != null)
            {
                txtCodigoInterno.Text = ayuda.ProductoSeleccionado.codigointerno.ToString();
                await ConsultarStock(ayuda.ProductoSeleccionado.codigointerno);
            }
        }

        private async Task ConsultarStock(int codigoInterno)
        {
            try
            {
                var body = new
                {
                    local = LOCAL,
                    codigo = codigoInterno.ToString()
                };

                string json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await client.PostAsync($"{Host}Stock/saldo", content);
                response.EnsureSuccessStatusCode();

                string result = await response.Content.ReadAsStringAsync();
                var saldos = JsonConvert.DeserializeObject<ConsultaSaldosResponse>(result);

                if (saldos?.status == "OK" && saldos.data != null && saldos.data.Count > 0)
                    txtStock.Text = saldos.data[0].disponible;
                    
                else
                    txtStock.Text = "0";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar stock: {ex.Message}");
                txtStock.Text = "0";
            }
            txtCantidad.Focus();
        }


        private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtCodigoInterno.Text) ||
                    string.IsNullOrWhiteSpace(txtCantidad.Text) ||
                    cmbTipo.SelectedItem == null)
                {
                    MessageBox.Show("Debe completar todos los campos.", "Atención",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var body = new[]
                {
                    new
                    {
                        correlativo = 0,
                        codigoLocal = LOCAL,
                        sku = int.Parse(txtCodigoInterno.Text),
                        cantidad = int.Parse(txtCantidad.Text),
                        tipo = cmbTipo.SelectedItem.ToString()
                    }
                };

                string json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await client.PostAsync($"{Host}Stock/grabarmermas", content);
                string result = await response.Content.ReadAsStringAsync();

                MessageBox.Show($"Respuesta del servidor:\n{result}",
                    "Resultado", MessageBoxButton.OK, MessageBoxImage.Information);

                CargarMermas();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al grabar merma: {ex.Message}");
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
        private void txtCantidad_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(txtCantidad.Text, out int cantidad))
            {
                if (cantidad == 0)
                {
                    txtCantidad.Text = "";
                }
            }
            else
            {
                txtCantidad.Text = "";
            }

            txtCantidad.CaretIndex = txtCantidad.Text.Length;
        }
        private void txtCodigo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (int.TryParse(txtCodigoInterno.Text, out int cantidad))
            {
                if (cantidad == 0)
                {
                    txtCodigoInterno.Text = "";
                }
            }
            else
            {
                txtCodigoInterno.Text = "";
            }

            txtCodigoInterno.CaretIndex = txtCodigoInterno.Text.Length;
        }

    }

    // ✅ Modelos de respuesta
    public class MermaResponse
    {
        public int correlativo { get; set; }
        public int codigoLocal { get; set; }
        public int sku { get; set; }
        public int cantidad { get; set; }
        public string tipo { get; set; }
    }

    public class ConsultaSaldosResponse
    {
        public string status { get; set; }
        public List<SaldoProducto> data { get; set; }
    }

    public class SaldoProducto
    {
        public int local { get; set; }
        public string codigo { get; set; }
        public string disponible { get; set; }
        public string costopromedio { get; set; }
        public string fecharecepcion { get; set; }
        public string fechaultimaventa { get; set; }
    }

    public class TipoMermaResponse
    {
        public string status { get; set; }
        public List<TipoMerma> data { get; set; }
    }

    public class TipoMerma
    {
        public int tipomerma { get; set; }
        public string nombremerma { get; set; }
    }
}
