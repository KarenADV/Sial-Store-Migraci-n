using ClosedXML.Excel;
using Microsoft.Win32;
using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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


namespace SialStore.Views.Inventario.Informes
{
    /// <summary>
    /// Lógica de interacción para InformeFoliosEnInventario.xaml
    /// </summary>
    public partial class InformeFoliosEnInventario : Page
    {
        private int _contadorItem = 1;
        private readonly HttpClient client = new HttpClient();
        string Host = GlobalConfig.Host;
        int LOCAL = GlobalConfig.Local;
        string Token = GlobalConfig.Token;
        public class ProductoRespaldo
        {
            public int Item { get; set; }
            public string Folio { get; set; }
            public string CantFolio { get; set; }
            public string TipoFolio { get; set; }
        }

        public class ApiResponse
        {
            public string status { get; set; }
            public string mensaje { get; set; }
            public List<ProductoRespaldoRaw> data { get; set; }
        }

        public class ProductoRespaldoRaw
        {
            public string codigointerno { get; set; }
            public string nombreproducto { get; set; }
            public string codigobarra { get; set; }
            public int saldorespaldo { get; set; }
            public double costorespaldo { get; set; }
            public double preciorespaldo { get; set; }
        }

        public class ProductoBarra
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
            public string temporada { get; set; }
            public string temporada_comercial { get; set; }
            public string prenda { get; set; }
            public string talla { get; set; }
        }

        public class ProductoResponseData
        {
            public string status { get; set; }
            public List<ProductoBarra> data { get; set; }
        }

        public InformeFoliosEnInventario()
        {
            InitializeComponent();
            txtCodigo.Focus();
        }


        private async void btnConsultar_Click(object sender, RoutedEventArgs e)
        {
            LoadingIndicatorPanel.Visibility = Visibility.Visible;
            dgFolios.ItemsSource = null;

            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
            {
                MessageBox.Show("Debe ingresar un código antes de consultar.",
                                "Validación",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                txtCodigo.Focus();
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                return;
            }

            try
            {
                string url = $"{Host}Inventarios/consultaconteo";

                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token);

                    var infosend = new
                    {
                        codigolocal = LOCAL,
                        codigointerno = txtCodigo.Text,
                    };

                    string json = System.Text.Json.JsonSerializer.Serialize(infosend);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(url, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show($"Error al consultar API: {response.StatusCode}",
                                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    var result = System.Text.Json.JsonSerializer.Deserialize<ApiResponse>(jsonResponse,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (result == null)
                    {
                        MessageBox.Show("Respuesta inválida del servidor.",
                                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (result.status == "OK" && result.data != null && result.data.Count > 0)
                    {
                        int contador = 1;

                        var lista = result.data.Select(x => new ProductoRespaldo
                        {
                            Item = contador++,              // ← NUEVO: para la columna Item
                            Folio = x.codigointerno,
                            CantFolio = x.codigobarra,
                            TipoFolio = x.nombreproducto,
                        }).ToList();

                        dgFolios.ItemsSource = lista;
                    }
                    else
                    {
                        MessageBox.Show(result.mensaje ?? "No se encontraron registros.",
                                        "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar API:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btn_exportar.IsEnabled = true;
            }
        }

        private void btnExportar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Obtener datos del DataGrid
                var lista = dgFolios.ItemsSource?.Cast<ProductoRespaldo>().ToList();

                if (lista == null || !lista.Any())
                {
                    MessageBox.Show("No hay registros para exportar.", "Aviso",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = "InformeFolios.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("Folios");

                        // Obtener propiedades de la clase
                        var propiedades = typeof(ProductoRespaldo).GetProperties();

                        // Encabezados
                        for (int i = 0; i < propiedades.Length; i++)
                        {
                            ws.Cell(1, i + 1).Value = propiedades[i].Name;
                            ws.Cell(1, i + 1).Style.Font.Bold = true;
                        }

                        // Llenar filas
                        int fila = 2;
                        foreach (var item in lista)
                        {
                            for (int col = 0; col < propiedades.Length; col++)
                            {
                                ws.Cell(fila, col + 1).Value =
                                    propiedades[col].GetValue(item)?.ToString() ?? "";
                            }
                            fila++;
                        }

                        // Ajustar ancho
                        ws.Columns().AdjustToContents();

                        // Guardar archivo
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Archivo exportado correctamente.", "Éxito",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void cbBusquedas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbBusquedas.SelectedItem is ComboBoxItem item)
            {
                if (item.Tag == null)
                    return;

                int id;
                if (!int.TryParse(item.Tag.ToString(), out id))
                    return;

                if (id == 0)
                    return;

                switch (id)
                {
                    case 1:
                        BtnBuscarPorBarra_Click(sender, null);
                        break;

                    case 2:
                        BtnBuscarPorDescripcion_Click(sender, null);
                        break;

                    case 3:
                        BtnBuscarPorModelo_Click(sender, null);
                        break;
                }

            }
        }
        private async void BtnBuscarPorBarra_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupBarraView
            {
                Owner = Application.Current.MainWindow
            };

            if (popup.ShowDialog() == true)
            {
                string barra = popup.CodigoBarraIngresado;
                if (!string.IsNullOrWhiteSpace(barra))
                {
                    var producto = await ValidarProducto(null, barra, null);


                    if (producto != null)
                    {
                        txtCodigo.Text = producto.codigointerno.ToString();
                    }
                    else
                    {
                        MessageBox.Show("No se encontró producto para la barra ingresada.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
        }

        private void BtnBuscarPorDescripcion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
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
                    Host + "SialStore/Productos/consulta",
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

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
}



