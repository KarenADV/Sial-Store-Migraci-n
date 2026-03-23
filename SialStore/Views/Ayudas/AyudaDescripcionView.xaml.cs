using SialStore.Helpers;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace SialStore
{
    public partial class AyudaDescripcionView : Window
    {
        public UnProductoView.Producto ProductoSeleccionado { get; private set; }
        private List<UnProductoView.Producto> productosOriginales = new List<UnProductoView.Producto>();
        private readonly string _token;
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public AyudaDescripcionView(string token)
        {
            InitializeComponent();
            _token = token;
            txtBuscar.Focus();
        }

        #region Placeholder TextBox
        private void txtBuscar_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtBuscar.Text == "Ingrese descripción...")
                txtBuscar.Text = "";
        }

        private void txtBuscar_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBuscar.Text))
                txtBuscar.Text = "Ingrese descripción...";
        }
        #endregion

        //private async Task CargarTodosProductosAsync()
        //{
        //    productosOriginales = await BuscarCoincidenciasPorDescripcion("");
        //    dgProductos.ItemsSource = productosOriginales;
        //}

        private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            string filtro = txtBuscar.Text.Trim();
            var coincidencias = await BuscarCoincidenciasPorDescripcion(filtro);

            dgProductos.ItemsSource = coincidencias;

            if (coincidencias == null || coincidencias.Count == 0)
            {
                MessageBox.Show("No se encontraron coincidencias.", "Sin resultados",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void dgProductos_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            SeleccionarProducto();
        }

        private void BtnAceptar_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarProducto();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void SeleccionarProducto()
        {
            if (dgProductos.SelectedItem is UnProductoView.Producto producto)
            {
                ProductoSeleccionado = producto;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Debe seleccionar un producto.", "Atención",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #region Búsqueda en API
        private async Task<List<UnProductoView.Producto>> BuscarCoincidenciasPorDescripcion(string descripcion)
        {
            try
            {
                using var httpClient = new HttpClient();

                // Asegurar que el token no sea nulo o vacío
                string tokenLimpio = _token?.Replace("Bearer ", "")?.Trim();
                if (string.IsNullOrEmpty(tokenLimpio))
                {
                    MessageBox.Show("Token de autenticación no disponible.", "Error de autenticación",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return new List<UnProductoView.Producto>();
                }

                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", tokenLimpio);

                // ✅ Se agregan modelo y color vacíos (requeridos por la API)
                var requestData = new
                {
                    codigolocal = LOCAL,
                    codigointerno = "",
                    codigobarra = "",
                    descripcion = descripcion,
                    modelo = "",
                    color = ""
                };

                string json = JsonSerializer.Serialize(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                //// Mostrar JSON enviado (para depurar)
                //MessageBox.Show($"JSON ENVIADO:\n{json}", "Depuración - Envío");

                var response = await httpClient.PostAsync(
                    Host + "Productos/consulta", content);

                string responseJson = await response.Content.ReadAsStringAsync();

                // Mostrar respuesta cruda (para depurar)
                //MessageBox.Show($"RESPUESTA RAW:\n{responseJson}", "Depuración - Respuesta");

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error HTTP: {(int)response.StatusCode}\n{response.ReasonPhrase}",
                                    "Error en la solicitud", MessageBoxButton.OK, MessageBoxImage.Error);
                    return new List<UnProductoView.Producto>();
                }

                var resultado = JsonSerializer.Deserialize<RootResponse>(responseJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (resultado == null)
                {
                    MessageBox.Show("La respuesta del servidor es nula o no tiene formato esperado.",
                                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return new List<UnProductoView.Producto>();
                }

                return resultado.Data ?? new List<UnProductoView.Producto>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al buscar productos:\n{ex.Message}", "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                return new List<UnProductoView.Producto>();
            }
        }

        public class RootResponse
        {
            public string Status { get; set; }
            public List<UnProductoView.Producto> Data { get; set; }
        }
        #endregion

        private async void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string filtro = txtBuscar.Text.Trim();

                if (string.IsNullOrEmpty(filtro))
                    return;

                var coincidencias = await BuscarCoincidenciasPorDescripcion(filtro);

                dgProductos.ItemsSource = coincidencias;

                if (coincidencias == null || coincidencias.Count == 0)
                {
                    MessageBox.Show("No se encontraron coincidencias.", "Sin resultados",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }

                e.Handled = true;
            }
        }

    }
}
