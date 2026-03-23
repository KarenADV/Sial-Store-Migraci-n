using SialStore.Helpers;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SialStore
{
    public partial class UnProductoView : Page
    {
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public UnProductoView()
        {
            InitializeComponent();
            txtCodigoInterno.Focus();
        }

        private async void BtnBuscarPorBarra_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupBarraView();
            popup.Owner = Application.Current.MainWindow;

            if (popup.ShowDialog() == true)
            {
                string barra = popup.CodigoBarraIngresado;
                if (!string.IsNullOrWhiteSpace(barra))
                    await BuscarProducto(null, barra, null);
            }
        }

        // 🔍 NUEVA versión del botón de descripción
        private void BtnBuscarPorDescripcion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Pasar el token global al crear la ventana de ayuda
                var ayudaDescripcion = new AyudaDescripcionView(GlobalConfig.Token)
                {
                    Owner = Application.Current.MainWindow
                };

                if (ayudaDescripcion.ShowDialog() == true)
                {
                    var producto = ayudaDescripcion.ProductoSeleccionado;
                    if (producto != null)
                    {
                        txtCodigoInterno.Text = producto.codigointerno.ToString();
                        txtCodigoBarra.Text = producto.codigobarra;
                        txtDescripcion.Text = producto.nombreproducto;
                        txtPrecio.Text = producto.precioventa.ToString();

                        txtClase.Text = producto.clase;
                        txtMarca.Text = producto.marca;
                        txtGenero.Text = producto.genero;
                        txtLinea.Text = producto.linea;
                        txtModelo.Text = producto.modelo;
                        txtColor.Text = producto.color;
                        txtTalnum.Text = producto.talla;
                        txtTemporada.Text = producto.temporada;
                        txtTemporadaComercial.Text = producto.temporada_comercial;
                        txtPrenda.Text = producto.prenda;
                    }
                    else
                    {
                        MessageBox.Show("No se seleccionó ningún producto.", "Atención",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir la búsqueda por descripción:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }




        // 🔎 Nueva búsqueda múltiple
        private async Task<List<Producto>> BuscarCoincidenciasPorDescripcion(string descripcion)
        {
            var datos = new
            {
                codigolocal = LOCAL,
                codigointerno = 0,
                codigobarra = "",
                descripcion = descripcion
            };

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var json = JsonConvert.SerializeObject(datos);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(Host + "Productos/consulta", content);
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error: {response.StatusCode}\n{result}", "Error en la solicitud",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return null;
                }

                try
                {
                    dynamic resultado = JsonConvert.DeserializeObject(result);

                    if (resultado.status == "OK")
                    {
                        var lista = new List<Producto>();
                        foreach (var item in resultado.data)
                        {
                            lista.Add(new Producto
                            {
                                codigointerno = (int)item.codigointerno,
                                codigobarra = (string)item.codigobarra,
                                nombreproducto = (string)item.nombreproducto,
                                precioventa = (decimal)item.precioventa,
                                clase = (string)item.clase,
                                marca = (string)item.marca,
                                genero = (string)item.genero,
                                linea = (string)item.linea,
                                modelo = (string)item.modelo,
                                color = (string)item.color,
                                talla = (string)item.talla,
                                temporada = (string)item.temporada,
                                temporada_comercial = (string)item.temporada_comercial,
                                prenda = (string)item.prenda
                            });
                        }
                        return lista;
                    }
                }
                catch
                {
                    MessageBox.Show("Error al procesar la respuesta del servidor.",
                        "Error de formato", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                return null;
            }
        }

        private async Task BuscarProducto(int? codigoInterno, string codigobarra, string descripcion)
        {
            var datos = new
            {
                codigolocal = LOCAL,
                codigointerno = codigoInterno ?? 0,
                codigobarra = codigobarra ?? "",
                descripcion = descripcion ?? ""
            };

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var json = JsonConvert.SerializeObject(datos);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(Host + "Productos/consulta", content);
                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Error: {response.StatusCode}\n{result}", "Error en la solicitud",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                dynamic resultado = JsonConvert.DeserializeObject(result);

                if (resultado.status == "OK" && resultado.data.Count > 0)
                {
                    var producto = resultado.data[0];
                    txtCodigoInterno.Text = producto.codigointerno.ToString();
                    txtCodigoBarra.Text = producto.codigobarra;
                    txtDescripcion.Text = producto.nombreproducto;
                    txtPrecio.Text = producto.precioventa.ToString();
                    txtClase.Text = producto.clase;
                    txtMarca.Text = producto.marca;
                    txtGenero.Text = producto.genero;
                    txtLinea.Text = producto.linea;
                    txtModelo.Text = producto.modelo;
                    txtColor.Text = producto.color;
                    txtTalnum.Text = producto.talla;
                    txtTemporada.Text = producto.temporada;
                    txtTemporadaComercial.Text = producto.temporada_comercial;
                    txtPrenda.Text = producto.prenda;

                    // Si quieres, puedes mostrar temporada y prenda en TextBox adicionales
                }
                else
                {
                    MessageBox.Show("No se encontraron coincidencias.", "Sin resultados",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

       


        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        public class Producto
        {
            public int codigointerno { get; set; }
            public string codigobarra { get; set; }
            public string nombreproducto { get; set; }
            public decimal precioventa { get; set; }
            public string clase { get; set; }
            public string marca { get; set; }
            public string genero { get; set; }
            public string linea { get; set; }
            public string modelo { get; set; }
            public string color { get; set; }
            public string talla { get; set; }
            public string temporada { get; set; }
            public string temporada_comercial { get; set; }
            public string prenda { get; set; }
        }
    }

    // 🪟 Popup de búsqueda
    public class VentanaBusquedaProducto : Window
    {
        public UnProductoView.Producto ProductoSeleccionado { get; private set; }

        public VentanaBusquedaProducto(List<UnProductoView.Producto> productos)
        {
            Title = "Coincidencias de Productos";
            Width = 600;
            Height = 400;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;

            var grid = new DataGrid
            {
                ItemsSource = productos,
                AutoGenerateColumns = false,
                CanUserAddRows = false,
                SelectionMode = DataGridSelectionMode.Single,
                Margin = new Thickness(10)
            };

            grid.Columns.Add(new DataGridTextColumn { Header = "Código Interno", Binding = new System.Windows.Data.Binding("codigointerno"), Width = 120 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Código Barra", Binding = new System.Windows.Data.Binding("codigobarra"), Width = 150 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Descripción", Binding = new System.Windows.Data.Binding("nombreproducto"), Width = 200 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Precio", Binding = new System.Windows.Data.Binding("precioventa"), Width = 100 });

            grid.MouseDoubleClick += (s, e) =>
            {
                if (grid.SelectedItem is UnProductoView.Producto p)
                {
                    ProductoSeleccionado = p;
                    DialogResult = true;
                    Close();
                }
            };

            Content = grid;
        }
    }
}
