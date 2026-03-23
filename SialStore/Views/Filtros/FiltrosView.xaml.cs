using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SialStore
{
    public partial class FiltrosView : Window
    {
        private readonly HttpClient httpClient = new HttpClient();
        private JObject data;
        public string Host = GlobalConfig.Host;
        // Evento que enviará los filtros aplicados a ProductosView
        public event Action<Dictionary<string, List<string>>> FiltrosAplicados;

        public FiltrosView()
        {
            InitializeComponent();
            ConfigurarHttpClient();
            CargarFiltros();
        }

        private void ConfigurarHttpClient()
        {
            if (!string.IsNullOrEmpty(GlobalConfig.Token))
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));
            }

            httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        }

        private List<string> GetListSafe(string key)
        {
            var lista = new List<string>();
            var filtros = data?["filtros"];
            if (filtros?[key] is JArray array)
            {
                foreach (var item in array)
                {
                    lista.Add(item.ToString());
                }
            }
            return lista;
        }

        private async void CargarFiltros()
        {
            try
            {
                string url = Host + "Filtros/consulta";

                var content = new StringContent("{}", Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(url, content);

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error al consultar filtros: {response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var rawJson = await response.Content.ReadAsStringAsync();
                var cleanedJson = JsonConvert.DeserializeObject<string>(rawJson);

                data = JObject.Parse(cleanedJson);

                // 4️⃣ Cargar listas en los ListBox
                lstClase.ItemsSource = GetListSafe("clase_ma");
                lstMarca.ItemsSource = GetListSafe("marca_ma");
                lstGenero.ItemsSource = GetListSafe("genero_ma");
                lstLinea.ItemsSource = GetListSafe("linea_ma");
                lstTemporada.ItemsSource = GetListSafe("temporada_ma");
                lstTempComercial.ItemsSource = GetListSafe("temporada_comercial");
                lstPrenda.ItemsSource = GetListSafe("prenda_ma");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al conectar con el servidor:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 🔹 LIMPIAR
        private void BtnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            LimpiarItemsControl(lstClase);
            LimpiarItemsControl(lstMarca);
            LimpiarItemsControl(lstGenero);
            LimpiarItemsControl(lstLinea);
            LimpiarItemsControl(lstTemporada);
            LimpiarItemsControl(lstTempComercial);
            LimpiarItemsControl(lstPrenda);

            // Limpiar JSON interno (si se usa para los filtros)
            data = new JObject();

            MessageBox.Show("Filtros limpiados correctamente.",
                "Filtros", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // 🔹 Marca todos los CheckBox como desmarcados
        private void LimpiarItemsControl(ItemsControl control)
        {
            foreach (var item in control.Items)
            {
                var container = control.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                if (container == null)
                    continue;

                var checkBox = FindVisualChild<CheckBox>(container);
                if (checkBox != null)
                {
                    checkBox.IsChecked = false;
                }
            }
        }

        // 🔹 Obtiene los ítems marcados de una lista
        private List<string> GetCheckedItems(ListBox listBox)
        {
            var seleccionados = new List<string>();

            foreach (var item in listBox.Items)
            {
                var container = listBox.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                if (container == null)
                    continue;

                var checkBox = FindVisualChild<CheckBox>(container);
                if (checkBox != null && checkBox.IsChecked == true)
                {
                    seleccionados.Add(item.ToString());
                }
            }

            return seleccionados;
        }

        // 🔹 Busca un control hijo dentro de un DataTemplate
        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T correctlyTyped)
                    return correctlyTyped;

                var descendant = FindVisualChild<T>(child);
                if (descendant != null)
                    return descendant;
            }
            return null;
        }
        private void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            var filtros = new Dictionary<string, List<string>>
            {
                { "clase_ma", GetCheckedItems(lstClase) },
                { "marca_ma", GetCheckedItems(lstMarca) },
                { "genero_ma", GetCheckedItems(lstGenero) },
                { "linea_ma", GetCheckedItems(lstLinea) },
                { "temporada_ma", GetCheckedItems(lstTemporada) },
                { "temporada_comercial", GetCheckedItems(lstTempComercial) },
                { "prenda_ma", GetCheckedItems(lstPrenda) }
            };

            // Eliminar categorías vacías
            var filtrosFiltrados = filtros
                .Where(f => f.Value != null && f.Value.Count > 0)
                .ToDictionary(f => f.Key, f => f.Value);

            // Enviar los filtros aplicados (si hay, o vacíos)
            FiltrosAplicados?.Invoke(filtrosFiltrados);

            

            this.Close();
        }
    
    }
}


