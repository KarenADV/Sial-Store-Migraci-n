using ClosedXML.Excel;
using Microsoft.Win32;
using Newtonsoft.Json;
using SialStore.Helpers;
using SialStore.Views;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SialStore
{
    public partial class ConsultaMovimientoDeUnProductoView : Page
    {
        private readonly HttpClient client = new HttpClient();
        private List<Movimiento> allMovimientos = new List<Movimiento>();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public ConsultaMovimientoDeUnProductoView()
        {
            InitializeComponent();
            txtCodigo.Focus();
            
        }

        // 🔹 Consultar movimientos por código interno
        private async void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
            {
                MessageBox.Show("Ingrese un código.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dpDesde.SelectedDate == null || dpHasta.SelectedDate == null)
            {
                MessageBox.Show("Debe seleccionar una fecha de inicio y una fecha final.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 1️⃣ Validar producto
                var productoValido = await ValidarProducto(txtCodigo.Text, null, null);
                if (productoValido == null)
                {
                    MessageBox.Show("El producto ingresado no existe.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                lblNombreProducto.Content = productoValido.nombreproducto ?? "Producto sin nombre";
                LoadingIndicatorPanel.Visibility = Visibility.Visible;

                // 2️⃣ Preparar fechas para la API (fecini = desde -1 día)
                DateTime fechaIni = dpDesde.SelectedDate.Value.AddDays(-1);
                DateTime fechaFin = dpHasta.SelectedDate.Value;

                string feciniFormateada = fechaIni.ToString("yyyyMMdd");
                string fecfinFormateada = fechaFin.ToString("yyyyMMdd");

                // 3️⃣ Crear request para movimientos
                var requestDataMov = new
                {
                    local = LOCAL,
                    codigo = productoValido.codigointerno.ToString(),
                    fecini = Convert.ToInt32(feciniFormateada),
                    fecfin = Convert.ToInt32(fecfinFormateada)
                };

                string jsonMov = JsonConvert.SerializeObject(requestDataMov);
                //MessageBox.Show(jsonMov, "JSON Enviado Movimientos"); // Para depuración

                var content = new StringContent(jsonMov, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                // 4️⃣ Llamada a la API de movimientos
                HttpResponseMessage response = await client.PostAsync(
                   Host + "Stock/movimientosproducto", content);

                string result = await response.Content.ReadAsStringAsync();
                //MessageBox.Show(result, "Respuesta API Movimientos"); // Para depuración

                response.EnsureSuccessStatusCode();

                var movimientosResponse = JsonConvert.DeserializeObject<MovimientosResponse>(result);

                // 5️⃣ Mostrar movimientos
                if (movimientosResponse.status == "OK" && movimientosResponse.data != null && movimientosResponse.data.Count > 0)
                {
                    allMovimientos = movimientosResponse.data;
                    dgMovimientos.ItemsSource = allMovimientos;
                }
                else
                {
                    dgMovimientos.ItemsSource = null;
                    MessageBox.Show("No se encontraron movimientos para este producto.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar movimientos: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btn_exportar.IsEnabled = true;
            }
        }

            private void cbBusquedas_SelectionChanged(object sender, SelectionChangedEventArgs e)
            {
            if (cbBusquedas2.SelectedItem is ComboBoxItem item)
            {
                if (item.Tag == null)
                    return;

                int id;
                if (!int.TryParse(item.Tag.ToString(), out id))
                    return;

                // Ignorar la opción "Seleccione opción"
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





        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (allMovimientos == null || !allMovimientos.Any())
                {
                    MessageBox.Show("No hay movimientos para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = "MovimientosProducto.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("Movimientos");

                        var propiedades = typeof(Movimiento).GetProperties();
                        for (int i = 0; i < propiedades.Length; i++)
                            ws.Cell(1, i + 1).Value = propiedades[i].Name;

                        int fila = 2;
                        foreach (var m in allMovimientos)
                        {
                            for (int col = 0; col < propiedades.Length; col++)
                            {
                                object valor = propiedades[col].GetValue(m);
                                ws.Cell(fila, col + 1).Value = valor?.ToString() ?? "";
                            }
                            fila++;
                        }

                        ws.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Movimientos exportados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 🔹 Buscar por código de barras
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
                        lblNombreProducto.Content = producto.nombreproducto ?? "Producto sin nombre";
                        BtnConsultar_Click(null, null);
                    }
                    else
                    {
                        MessageBox.Show("No se encontró producto para la barra ingresada.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
        }

        // 🔹 Buscar por descripción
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
                    lblNombreProducto.Content = producto.nombreproducto ?? "Producto sin nombre";

                    // Llama al método de consulta del producto
                    BtnConsultar_Click(null, null);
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
                lblNombreProducto.Content = producto.nombreproducto ?? "Producto sin nombre";
                BtnConsultar_Click(null, null);
            }
        }

        // 🔹 Validar producto
        // 🔹 Validar producto (ahora con modelo y color)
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

        private readonly SaldoViewModel productoSeleccionado;
        

        private readonly bool _abiertaDesdeStockNegativos;

        public ConsultaMovimientoDeUnProductoView(SaldoViewModel productoSeleccionado = null)
        {
            InitializeComponent();

            if (productoSeleccionado != null)
            {
                _abiertaDesdeStockNegativos = true; // ✅ Marcamos que viene desde el stock negativo

                txtCodigo.Text = productoSeleccionado.SKU ?? string.Empty;
                lblNombreProducto.Content = productoSeleccionado.Descripcion ?? "Producto sin nombre";
            }
            else
            {
                _abiertaDesdeStockNegativos = false; // ✅ Abierta directamente
            }
        }


        // 🔹 Clases auxiliares
        public class Movimiento
        {
            public int codEmpMe { get; set; }
            public int codLocMe { get; set; }
            public string codIntMe { get; set; }
            public int codBodMe { get; set; }
            public int fecMovMe { get; set; }
            public string tipMovMe { get; set; }
            public int nroMovMe { get; set; }
            public string tipDocMe { get; set; }
            public int nroDocMe { get; set; }
            public string estadoMe { get; set; }
            public int canMovMe { get; set; }
            public int ctoMovMe { get; set; }
            public decimal preMovMe { get; set; }
            public string tipComMe { get; set; }
            public int origenMe { get; set; }
            public int destinoMe { get; set; }
            public int terminalMe { get; set; }
            public long transaccionMe { get; set; }
            public string glosamov { get; set; }
        }

        public class MovimientosResponse
        {
            public string status { get; set; }
            public List<Movimiento> data { get; set; }
        }

        public class ProductoResponseData
        {
            public string status { get; set; }
            public List<ProductoBarra> data { get; set; }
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

        private void txtCodigo_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
    }
}
