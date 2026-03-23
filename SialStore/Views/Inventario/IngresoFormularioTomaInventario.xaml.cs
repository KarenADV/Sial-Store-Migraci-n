using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.TextFormatting;

namespace SialStore.Views.Inventario
{
    public partial class IngresoFormularioTomaInventario : Page
    {
        private readonly HttpClient client = new HttpClient();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;

        private List<TomaInventarioModel> listaInventario = new List<TomaInventarioModel>();
        public class ConteoInventarioWS
        {
            public int codigolocal { get; set; }
            public int codigobodega { get; set; }
            public int codigointerno { get; set; }
            public double cantidadconteo { get; set; }
        }
        public class TomaInventarioModel : INotifyPropertyChanged
        {
            private string _barra;
            private string _descripcion;
            private string _cantidad;
            private string _sku;

            public string SKU
            {
                get => _sku;
                set { _sku = value; OnPropertyChanged(nameof(SKU)); }
            }

            public string Barra
            {
                get => _barra;
                set { _barra = value; OnPropertyChanged(nameof(Barra)); }
            }

            public string Descripcion
            {
                get => _descripcion;
                set { _descripcion = value; OnPropertyChanged(nameof(Descripcion)); }
            }

            public string Cantidad
            {
                get => _cantidad;
                set { _cantidad = value; OnPropertyChanged(nameof(Cantidad)); }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged(string name)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        public class ProductoResponse
        {
            public string status { get; set; }
            public List<ProductoData> data { get; set; }
        }

        public class ProductoData
        {
            public int codigointerno { get; set; }
            public string codigobarra { get; set; }
            public string nombreproducto { get; set; }
            public decimal precioventa { get; set; }
            public string clase { get; set; }
            public string marca { get; set; }
            public string genero { get; set; }
            public string linea { get; set; }
            public string temporada { get; set; }
            public string temporada_comercial { get; set; }
            public string prenda { get; set; }
            public string modelo { get; set; }
            public string color { get; set; }
            public string talla { get; set; }
        }


        public IngresoFormularioTomaInventario()
        {
            InitializeComponent();
            dgTomaInventario.ItemsSource = listaInventario;
            btnAceptar.IsEnabled = true;
            btn_buscarporbarra.IsEnabled = false;
            btn_buscarpordescripcion.IsEnabled = false;
            btnguardar.IsEnabled = false;
        }


        private void btnAceptar_Click(object sender, RoutedEventArgs e)
        {
            AgregarNuevaFila();
            btnAceptar.IsEnabled = false;
            btn_buscarporbarra.IsEnabled = true;
            btn_buscarpordescripcion.IsEnabled = true;
            btnguardar.IsEnabled = true;

        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private async void btnguardar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var listaEnvio = listaInventario
                    .Where(f =>
                        int.TryParse(f.SKU, out _) &&
                        double.TryParse(f.Cantidad, out double c) &&
                        c > 0
                    )
                    .Select(f => new ConteoInventarioWS
                    {
                        codigolocal = LOCAL,
                        codigobodega = BODEGA,
                        codigointerno = int.Parse(f.SKU), // ✅ SKU es el código interno real
                        cantidadconteo = double.Parse(f.Cantidad)
                    })
                    .ToList();

                if (!listaEnvio.Any())
                {
                    MessageBox.Show("No hay productos válidos para guardar.", "Aviso",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                await EnviarConteoInventario(listaEnvio);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar conteo: " + ex.Message);
            }
        }

        private async Task EnviarConteoInventario(List<ConteoInventarioWS> data)
        {
            try
            {
                string url = $"{Host}Inventarios/cargarconteo";

                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", Token);

                var json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, content);
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error al enviar conteo:\n" + result,
                                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show("Conteo guardado correctamente",
                                "Éxito",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de comunicación: " + ex.Message);
            }
        }

        private void dgTomaInventario_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;

                dgTomaInventario.CommitEdit(DataGridEditingUnit.Cell, true);
                dgTomaInventario.CommitEdit(DataGridEditingUnit.Row, true);

                if (dgTomaInventario.CurrentItem is TomaInventarioModel fila)
                {
                    // ✅ Si presiona ENTER en Cantidad, sumar
                    if (dgTomaInventario.CurrentColumn.Header.ToString() == "Cantidad")
                    {
                        ActualizarTotalUnidades();
                        AgregarNuevaFila(); // opcional: crear nueva fila automática
                        return;
                    }

                    // ✅ Si presiona ENTER en Barra consulta producto
                    if (!string.IsNullOrWhiteSpace(fila.Barra))
                    {
                        EnviarFilaEndpoint(fila);
                    }
                }
            }
        }
        private void AgregarNuevaFila()
        {
            var existeFilaVacia = listaInventario.Any(f =>
                string.IsNullOrWhiteSpace(f.Barra) &&
                string.IsNullOrWhiteSpace(f.Descripcion) &&
                string.IsNullOrWhiteSpace(f.SKU)
            );

            if (existeFilaVacia)
                return;

            var nuevaFila = new TomaInventarioModel
            {
                SKU = "",
                Barra = "",
                Descripcion = "",
                Cantidad = ""
            };

            listaInventario.Add(nuevaFila);
            dgTomaInventario.Items.Refresh();

            dgTomaInventario.SelectedItem = nuevaFila;
            dgTomaInventario.ScrollIntoView(nuevaFila);

            dgTomaInventario.Dispatcher.BeginInvoke(new Action(() =>
            {
                dgTomaInventario.Focus();
                dgTomaInventario.CurrentCell = new DataGridCellInfo(nuevaFila, dgTomaInventario.Columns[1]);
                dgTomaInventario.BeginEdit();
            }), System.Windows.Threading.DispatcherPriority.Input);
        }


        private object CrearRequestProducto(string barra)
        {
            return new
            {
                codigolocal = LOCAL,
                codigointerno = "",
                codigobarra = barra,
                descripcion = "",
                modelo = "",
                color = ""
            };
        }

        private async void EnviarFilaEndpoint(TomaInventarioModel fila)
        {
            var requestData = CrearRequestProducto(fila.Barra);
            await ConsumirServicio(requestData, fila);
        }

        private async Task ConsumirServicio(object requestData, TomaInventarioModel fila)
        {
            try
            {
                string url = $"{Host}Productos/consulta";

                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token);

                var json = Newtonsoft.Json.JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, content);
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Error al consultar producto");
                    return;
                }

                var productoResponse =
                    Newtonsoft.Json.JsonConvert.DeserializeObject<ProductoResponse>(result);

                if (productoResponse?.status == "OK" && productoResponse.data.Any())
                {
                    var producto = productoResponse.data.First();

                    // ✅ SE ACTUALIZA LA FILA ACTUAL
                    fila.SKU = producto.codigointerno.ToString();
                    fila.Barra = producto.codigobarra;
                    fila.Descripcion = producto.nombreproducto;

                    dgTomaInventario.Items.Refresh();

                    // ✅ SE AGREGA NUEVA FILA AUTOMÁTICAMENTE
                    dgTomaInventario.SelectedItem = fila;
                    dgTomaInventario.ScrollIntoView(fila);

                    // 👉 Columna CANTIDAD (index 3)
                    dgTomaInventario.CurrentCell = new DataGridCellInfo(fila, dgTomaInventario.Columns[3]);
                    dgTomaInventario.BeginEdit();
                }
                else
                {
                    MessageBox.Show("Producto no encontrado");

                    // ✅ LIMPIAR LA FILA COMPLETA
                    fila.SKU = string.Empty;
                    fila.Barra = string.Empty;
                    fila.Descripcion = string.Empty;
                    fila.Cantidad = "0"; // si existe

                    dgTomaInventario.Items.Refresh();

                    // 👉 Volver a la columna SKU para que ingrese nuevamente
                    dgTomaInventario.CurrentCell = new DataGridCellInfo(fila, dgTomaInventario.Columns[0]);
                    dgTomaInventario.BeginEdit();

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error servicio: " + ex.Message);
            }
        }
        private void ActualizarTotalUnidades()
        {
            double total = 0;

            foreach (var item in listaInventario)
            {
                if (double.TryParse(item.Cantidad, out double cantidad))
                    total += cantidad;
            }

            lblUnidades.Text = total.ToString("N0"); // formato con separador de miles
        }
        private async void btn_buscarpordescripcion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var ayudaDescripcion = new AyudaDescripcionView(GlobalConfig.Token)
                {
                    Owner = Application.Current.MainWindow
                };

                if (ayudaDescripcion.ShowDialog() == true)
                {
                    var producto = ayudaDescripcion.ProductoSeleccionado;

                    if (producto == null)
                    {
                        MessageBox.Show("No se seleccionó ningún producto.");
                        return;
                    }

                    // 🔹 Buscar fila vacía
                    var filaVacia = listaInventario.LastOrDefault(f =>
                        string.IsNullOrWhiteSpace(f.Barra) &&
                        string.IsNullOrWhiteSpace(f.SKU) &&
                        string.IsNullOrWhiteSpace(f.Descripcion)
                    );

                    if (filaVacia == null)
                    {
                        filaVacia = new TomaInventarioModel();
                        listaInventario.Add(filaVacia);
                    }

                    filaVacia.SKU = producto.codigointerno.ToString();
                    filaVacia.Barra = producto.codigobarra;
                    filaVacia.Descripcion = producto.nombreproducto;
                    filaVacia.Cantidad = "";

                    dgTomaInventario.Items.Refresh();
                    dgTomaInventario.SelectedItem = filaVacia;
                    dgTomaInventario.ScrollIntoView(filaVacia);

                    dgTomaInventario.CurrentCell =
                        new DataGridCellInfo(filaVacia, dgTomaInventario.Columns[3]);

                    dgTomaInventario.BeginEdit();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir la búsqueda:\n{ex.Message}");
            }
        }

        private async Task<List<ProductoData>> BuscarCoincidenciasPorDescripcion(string descripcion)
        {
            var datos = new
            {
                codigolocal = LOCAL,
                codigointerno = "",
                codigobarra = "",
                descripcion = descripcion ?? "",
                modelo = "",
                color = ""
            };

            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", Token.Replace("Bearer ", ""));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var json = JsonConvert.SerializeObject(datos);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(Host + "Productos/consulta", content);
            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show($"Error: {response.StatusCode}\n{result}");
                return new List<ProductoData>();
            }

            var resultado = JsonConvert.DeserializeObject<ProductoResponse>(result);

            if (resultado?.status == "OK")
                return resultado.data;

            return new List<ProductoData>();
        }


        private void SoloNumeros_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Solo números enteros
            e.Handled = !int.TryParse(e.Text, out _);
        }
        private async void btn_buscarporbarra_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupBarraView();
            popup.Owner = Application.Current.MainWindow;

            if (popup.ShowDialog() == true)
            {
                string barra = popup.CodigoBarraIngresado;
                if (!string.IsNullOrWhiteSpace(barra))
                    await BuscarProducto("", barra, "", "", "");
            }
        }
        private async Task BuscarProducto(string codigoInterno, string codigobarra, string descripcion, string modelo, string color)
        {
            var datos = new
            {
                codigolocal = LOCAL,
                codigointerno = codigoInterno ?? "",
                codigobarra = codigobarra ?? "",
                descripcion = descripcion ?? "",
                modelo = modelo ?? "",
                color = color ?? ""
            };

            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", Token.Replace("Bearer ", ""));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var json = JsonConvert.SerializeObject(datos);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(Host + "Productos/consulta", content);
            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show($"Error: {response.StatusCode}\n{result}");
                return;
            }

            var resultado = JsonConvert.DeserializeObject<ProductoResponse>(result);

            if (resultado?.status != "OK" || resultado.data.Count == 0)
            {
                MessageBox.Show("Producto no encontrado.");
                return;
            }

            var p = resultado.data[0];

            var filaVacia = listaInventario.LastOrDefault(f =>
                string.IsNullOrWhiteSpace(f.Barra) &&
                string.IsNullOrWhiteSpace(f.SKU) &&
                string.IsNullOrWhiteSpace(f.Descripcion)
            );

            if (filaVacia == null)
            {
                filaVacia = new TomaInventarioModel();
                listaInventario.Add(filaVacia);
            }

            filaVacia.SKU = p.codigointerno.ToString();
            filaVacia.Barra = p.codigobarra;
            filaVacia.Descripcion = p.nombreproducto;
            filaVacia.Cantidad = "";

            dgTomaInventario.Items.Refresh();
            dgTomaInventario.SelectedItem = filaVacia;
            dgTomaInventario.ScrollIntoView(filaVacia);

            dgTomaInventario.CurrentCell =
                new DataGridCellInfo(filaVacia, dgTomaInventario.Columns[3]);

            dgTomaInventario.BeginEdit();
        }

        private void dgTomaInventario_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgTomaInventario.SelectedItem is TomaInventarioModel filaSeleccionada)
            {
                // Evitar borrar fila completamente vacía
                if (string.IsNullOrWhiteSpace(filaSeleccionada.Barra) &&
                    string.IsNullOrWhiteSpace(filaSeleccionada.Descripcion) &&
                    string.IsNullOrWhiteSpace(filaSeleccionada.SKU))
                    return;

                var resultado = MessageBox.Show(
                    "¿Desea eliminar esta línea del inventario?",
                    "Confirmar eliminación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (resultado == MessageBoxResult.Yes)
                {
                    listaInventario.Remove(filaSeleccionada);
                    dgTomaInventario.Items.Refresh();

                    // Actualiza total después de eliminar
                    ActualizarTotalUnidades();
                }
            }
        }
    }
}
