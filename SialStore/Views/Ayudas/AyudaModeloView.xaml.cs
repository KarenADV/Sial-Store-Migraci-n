using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SialStore
{
    public partial class AyudaModeloView : Window
    {

        private readonly string _token;
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public ProductoSeleccionado ProductoSeleccionado { get; private set; }

        public AyudaModeloView(string token)
        {
            InitializeComponent();
            _token = token;
            txtModelo.Focus();
        }

        private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            string modelo = txtModelo.Text?.Trim() ?? "";
            string color = (cmbColor.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";


            MessageBox.Show($"Buscando modelo: '{modelo}' | Color: '{color}'", "🔍 Depuración"); // 🟢

            if (string.IsNullOrWhiteSpace(modelo))
            {
                MessageBox.Show("Por favor, ingrese un modelo para buscar.", "Atención", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await BuscarProductosPorModelo(modelo, color);
        }


        private async Task BuscarProductosPorModelo(string modelo, string color)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

                    var body = new
                    {
                        codigolocal = LOCAL,
                        codigointerno = "",
                        codigobarra = "",
                        descripcion = "",
                        modelo = modelo,
                        color = color
                    };

                    string json = JsonConvert.SerializeObject(body, Formatting.Indented);
                    //MessageBox.Show(json, "📤 JSON Enviado a la API"); // 🟢 Depuración

                    var response = await client.PostAsync(Host + "Productos/consulta", new StringContent(json, Encoding.UTF8, "application/json"));

                    string content = await response.Content.ReadAsStringAsync();
                    //MessageBox.Show(content, "📥 Respuesta de la API"); // 🟢 Depuración

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show($"❌ Error HTTP {response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = JsonConvert.DeserializeObject<RespuestaProductos>(content);

                    // 🟢 Verificación del estado
                    if (result == null)
                    {
                        MessageBox.Show("No se pudo deserializar la respuesta del servidor.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    //MessageBox.Show($"Estado: {result.status}\nCantidad productos: {result.data?.Count ?? 0}", "ℹ Resultado API"); // 🟢 Depuración

                    if (result.status == "OK" && result.data != null && result.data.Count > 0)
                    {
                        dgResultados.ItemsSource = result.data;

                        // Poblar ComboBox con colores únicos
                        cmbColor.Items.Clear();
                        cmbColor.Items.Add("Todos");

                        var coloresUnicos = new HashSet<string>();
                        foreach (var p in result.data)
                            if (!string.IsNullOrWhiteSpace(p.color))
                                coloresUnicos.Add(p.color);

                        foreach (var c in coloresUnicos)
                            cmbColor.Items.Add(c);

                        cmbColor.SelectedIndex = 0; // "Todos"
                    }
                    else
                    {
                        dgResultados.ItemsSource = null;
                        MessageBox.Show("❌ No se encontraron productos con ese modelo o color.", "Sin resultados", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"💥 Error al consultar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private async void cmbColor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Permite volver a buscar con el color seleccionado
            if (!string.IsNullOrWhiteSpace(txtModelo.Text) && cmbColor.SelectedItem != null)
            {
                string modelo = txtModelo.Text.Trim();
                string color = cmbColor.SelectedItem.ToString() == "Todos" ? "" : cmbColor.SelectedItem.ToString();
                await BuscarProductosPorModelo(modelo, color);
            }
        }

        private void dgResultados_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgResultados.SelectedItem is ProductoSeleccionado producto)
            {
                ProductoSeleccionado = producto;
                DialogResult = true;
                Close();
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void txtModelo_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter) 
            {
                string modelo = txtModelo.Text?.Trim() ?? "";
                string color = (cmbColor.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";


                MessageBox.Show($"Buscando modelo: '{modelo}' | Color: '{color}'", "🔍 Depuración"); // 🟢

                if (string.IsNullOrWhiteSpace(modelo))
                {
                    MessageBox.Show("Por favor, ingrese un modelo para buscar.", "Atención", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                await BuscarProductosPorModelo(modelo, color);
            }
        }
    }

    public class RespuestaProductos
    {
        public string status { get; set; }
        public List<ProductoSeleccionado> data { get; set; }
    }

    public class ProductoSeleccionado
    {
        public int codigointerno { get; set; }
        public string codigobarra { get; set; }
        public string nombreproducto { get; set; }
        public string marca { get; set; }
        public string modelo { get; set; }
        public string color { get; set; }
    }
}
