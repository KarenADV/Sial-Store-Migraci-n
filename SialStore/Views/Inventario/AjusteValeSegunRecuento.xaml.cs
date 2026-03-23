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
using static SialStore.ConsultaMovimientoDeUnProductoView;

namespace SialStore.Views.Inventario
{
    /// <summary>
    /// Lógica de interacción para AjusteValeSegunRecuento.xaml
    /// </summary>
    public partial class AjusteValeSegunRecuento : Page
    {
        private readonly HttpClient client = new HttpClient();
        private readonly HttpClient _httpClient = new HttpClient();
        string Host = GlobalConfig.Host;
        int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;
        

    public class AjusteConteoRequest
    {
            public int codigolocal { get; set; }
            public int codigobodega { get; set; }
            public int codigointerno { get; set; }
            public int cantidadconteo { get; set; }
        }
        public AjusteValeSegunRecuento()
        {
            InitializeComponent();
            txtCodigo.Focus();
        }

        private async void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            await EnviarAjusteAsync();
        }

        private async Task EnviarAjusteAsync()
        {
            try
            {
                // Crear los datos del body
                var datos = new AjusteConteoRequest
                {
                    codigolocal = LOCAL,
                    codigobodega = BODEGA,
                    codigointerno = int.Parse(txtCodigo.Text),
                    cantidadconteo = int.Parse(txtCantidad.Text)
                };

                string url = Host + "Inventarios/ajustarconteo";

                var json = System.Text.Json.JsonSerializer.Serialize(datos);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // LIMPIAR headers antes de agregar nuevos
                _httpClient.DefaultRequestHeaders.Clear();

                // Agregar token correcto
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await _httpClient.PostAsync(url, content);

                string serverResponse = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Ajuste enviado correctamente.",
                        "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Error del servidor:\n{serverResponse}",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error:\n{ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        private bool _isHandlingSelectionChange = false;

        private void cbBusquedas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isHandlingSelectionChange)
                return;

            _isHandlingSelectionChange = true;

            try
            {
                if (cbBusquedas.SelectedItem is ComboBoxItem item)
                {
                    if (item.Tag == null)
                        return;

                    if (!int.TryParse(item.Tag.ToString(), out int id))
                        return;

                    if (id == 0)
                        return;

                    switch (id)
                    {
                        case 1:
                            BtnBuscarPorBarra_Click(null, null);
                            break;

                        case 2:
                            BtnBuscarPorDescripcion_Click(null, null);
                            break;

                        case 3:
                            BtnBuscarPorModelo_Click(null, null);
                            break;
                    }

                    // Volver a "Buscar por"
                    cbBusquedas.SelectedIndex = 0;
                }
            }
            finally
            {
                _isHandlingSelectionChange = false;
            }
        }

        private async void BtnBuscarPorBarra_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupBarraView
            {
                Owner = Window.GetWindow(this)
            };

            if (popup.ShowDialog() == true)
            {
                string barra = popup.CodigoBarraIngresado;

                var producto = await ValidarProducto(null, barra, null);

                if (producto != null)
                {
                    txtCodigo.Text = producto.codigointerno.ToString();
                    
                }
                else
                {
                    MessageBox.Show("No se encontró producto para la barra ingresada.",
                                    "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }
        private void BtnBuscarPorDescripcion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Pasamos el token global al crear la ventana de ayuda
                var ayuda = new AyudaDescripcionView(GlobalConfig.Token)
                {
                    Owner = Application.Current.MainWindow
                };

                bool? resultado = ayuda.ShowDialog();

                if (resultado == true && ayuda.ProductoSeleccionado != null)
                {
                    var producto = ayuda.ProductoSeleccionado;

                    

                    txtCodigo.Text = producto.codigointerno.ToString();
                    

                    
                    

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al buscar producto por descripción:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        // 🔹 Buscar por modelo
        private void BtnBuscarPorModelo_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AyudaModeloView(GlobalConfig.Token)
            {
                Owner = Application.Current.MainWindow
            };

            if (popup.ShowDialog() == true && popup.ProductoSeleccionado != null)
            {
                var producto = popup.ProductoSeleccionado;
                
                txtCodigo.Text = producto.codigointerno.ToString();
               
            }
        }
        private async Task<ProductoBarra> ValidarProducto(
            string codigoInterno,
            string codigoBarra,
            string descripcion,
            string modelo = "",
            string color = "")
        {
            try
            {
                // Crear objeto con nombres exactos que espera la API
                var requestData = new
                {
                    codigolocal = LOCAL,
                    codigointerno = string.IsNullOrWhiteSpace(codigoInterno) ? "" : codigoInterno.Trim(),
                    codigobarra = string.IsNullOrWhiteSpace(codigoBarra) ? "" : codigoBarra.Trim(),
                    descripcion = string.IsNullOrWhiteSpace(descripcion) ? "" : descripcion.Trim(),
                    modelo = string.IsNullOrWhiteSpace(modelo) ? "" : modelo.Trim(),
                    color = string.IsNullOrWhiteSpace(color) ? "" : color.Trim()
                };

                string json = JsonConvert.SerializeObject(requestData);
                //MessageBox.Show(json, "JSON Enviado Producto"); // Depuración

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                var response = await client.PostAsync(
                    Host+"Productos/consulta",
                    content);

                string result = await response.Content.ReadAsStringAsync();
                //MessageBox.Show(result, "Respuesta API Producto"); // Depuración

                if (!response.IsSuccessStatusCode)
                    return null;

                var prodResponse = JsonConvert.DeserializeObject<ProductoResponseData>(result);

                if (prodResponse?.status == "OK" && prodResponse.data != null && prodResponse.data.Count > 0)
                    return prodResponse.data.First();

                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al validar producto: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }

        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            txtCantidad.Text= string.Empty;
            txtCodigo.Text = string.Empty;
            btn_guardar.IsEnabled = false;
            btn_limpiar.IsEnabled = false;
        }
        private void SoloNumeros(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }
        private void ValidarCampos()
        {
            bool habilitar = !string.IsNullOrWhiteSpace(txtCodigo.Text)
                             && !string.IsNullOrWhiteSpace(txtCantidad.Text);

            btn_guardar.IsEnabled = habilitar;
            btn_limpiar.IsEnabled = habilitar;
        }

        private void ValidarCampos_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidarCampos();
        }

    }
}
