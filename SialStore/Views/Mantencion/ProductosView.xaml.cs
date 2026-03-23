using SialStore;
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
using System.Linq;

namespace SialStore
{
    public partial class ProductosView : Page
    {
        private List<Producto> todosProductos = new List<Producto>();
        private int paginaActual = 1;
        private int filasPorPagina = 50;
        private int totalPaginas = 1;
        public string Host = GlobalConfig.Host;


        public ProductosView()
        {
            InitializeComponent();
        }

        private async void CargarProductos(Dictionary<string, string> filtros = null)
        {
            try
            {
                txtCargando.Visibility = Visibility.Visible;
                dgProductos.ItemsSource = null;
                dgProductos.Visibility = Visibility.Collapsed;

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    string url = Host + "Productos/consultaconfiltro";

                    var body = new
                    {
                        filtros = new Dictionary<string, List<string>>
                        {
                            { "clase_ma", ObtenerListaFiltro(filtros, "clase") },
                            { "marca_ma", ObtenerListaFiltro(filtros, "marca") },
                            { "genero_ma", ObtenerListaFiltro(filtros, "genero") },
                            { "linea_ma", ObtenerListaFiltro(filtros, "linea") },
                            { "temporada_ma", ObtenerListaFiltro(filtros, "temporada") },
                            { "temporada_comercial", ObtenerListaFiltro(filtros, "tempComercial") },
                            { "prenda_ma", ObtenerListaFiltro(filtros, "prenda") }
                        }
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(body, Formatting.Indented), Encoding.UTF8, "application/json");
                    var response = await httpClient.PostAsync(url, content);

                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var resultado = JsonConvert.DeserializeObject<ApiResponse>(json);

                        if (resultado?.rows != null && resultado.rows.Count > 0)
                        {
                            todosProductos = resultado.rows;
                            paginaActual = 1;
                            totalPaginas = (int)Math.Ceiling((double)todosProductos.Count / filasPorPagina);
                            MostrarPagina();

                            paginacionPanel.Visibility = Visibility.Visible;
                        }
                        else
                        {
                            todosProductos.Clear();
                            dgProductos.ItemsSource = null;
                            MessageBox.Show("No se encontraron productos para los filtros seleccionados.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                            txtPaginaActual.Text = "Página 0";

                            paginacionPanel.Visibility = Visibility.Collapsed;
                        }
                    }
                    else
                    {
                        MessageBox.Show($"Error al obtener los productos: {response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar productos:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                txtCargando.Visibility = Visibility.Collapsed;
                dgProductos.Visibility = Visibility.Visible;
                btn_exportar.IsEnabled = true;
            }
        }

        private void MostrarPagina()
        {
            var itemsPagina = todosProductos
                .Skip((paginaActual - 1) * filasPorPagina)
                .Take(filasPorPagina)
                .ToList();

            dgProductos.ItemsSource = itemsPagina;
            txtPaginaActual.Text = $"Página {paginaActual} de {totalPaginas}";

            // Habilitar/deshabilitar botones
            btnPaginaAnterior.IsEnabled = paginaActual > 1;
            btnPaginaSiguiente.IsEnabled = paginaActual < totalPaginas;
        }

        private List<string> ObtenerListaFiltro(Dictionary<string, string> filtros, string clave)
        {
            if (filtros == null || !filtros.ContainsKey(clave) || string.IsNullOrWhiteSpace(filtros[clave]))
                return new List<string> { "" };

            return filtros[clave].Split(',')
                                 .Select(f => f.Trim())
                                 .Where(f => !string.IsNullOrEmpty(f))
                                 .ToList();
        }

        private void BtnFiltros_Click(object sender, RoutedEventArgs e)
        {
            var ventanaFiltros = new FiltrosView
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            ventanaFiltros.FiltrosAplicados += filtros =>
            {
                CargarProductos();
            };

            ventanaFiltros.ShowDialog();
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void BtnPaginaAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (paginaActual > 1)
            {
                paginaActual--;
                MostrarPagina();
            }
        }

        private void BtnPaginaSiguiente_Click(object sender, RoutedEventArgs e)
        {
            if (paginaActual < totalPaginas)
            {
                paginaActual++;
                MostrarPagina();
            }
        }

        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgProductos.ItemsSource == null)
                {
                    MessageBox.Show("No hay datos para exportar.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var productos = todosProductos;

                // Mostrar cuadro para seleccionar dónde guardar el archivo
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = $"Productos_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new ClosedXML.Excel.XLWorkbook())
                    {
                        var worksheet = workbook.Worksheets.Add("Productos");

                        // Cabeceras
                        worksheet.Cell(1, 1).Value = "Código Interno";
                        worksheet.Cell(1, 2).Value = "Clase";
                        worksheet.Cell(1, 3).Value = "Marca";
                        worksheet.Cell(1, 4).Value = "Género";
                        worksheet.Cell(1, 5).Value = "Línea";
                        worksheet.Cell(1, 6).Value = "Descripción";
                        worksheet.Cell(1, 7).Value = "Código Barra";
                        worksheet.Cell(1, 8).Value = "Temporada";
                        worksheet.Cell(1, 9).Value = "Temp. Comercial";
                        worksheet.Cell(1, 10).Value = "Prenda";
                        worksheet.Cell(1, 11).Value = "Precio";

                        // Aplicar formato de cabecera
                        var headerRange = worksheet.Range("A1:K1");
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#E5E7EB");
                        headerRange.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                        // Datos
                        int row = 2;
                        foreach (var p in productos)
                        {
                            worksheet.Cell(row, 1).Value = p.codint_ma;
                            worksheet.Cell(row, 2).Value = p.clase_ma;
                            worksheet.Cell(row, 3).Value = p.marca_ma;
                            worksheet.Cell(row, 4).Value = p.genero_ma;
                            worksheet.Cell(row, 5).Value = p.linea_ma;
                            worksheet.Cell(row, 6).Value = p.nomlar_ce;
                            worksheet.Cell(row, 7).Value = p.codean_ce;
                            worksheet.Cell(row, 8).Value = p.temporada_ma;
                            worksheet.Cell(row, 9).Value = p.temporada_comercial;
                            worksheet.Cell(row, 10).Value = p.prenda_ma;
                            worksheet.Cell(row, 11).Value = p.precio_pl;
                            row++;
                        }

                        // Ajustar el ancho de columnas automáticamente
                        worksheet.Columns().AdjustToContents();

                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Archivo Excel exportado correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }

    public class ApiResponse
    {
        public string status { get; set; }
        public List<Producto> rows { get; set; }
    }

    public class Producto
    {
        public string codint_ma { get; set; }
        public string clase_ma { get; set; }
        public string marca_ma { get; set; }
        public string genero_ma { get; set; }
        public string linea_ma { get; set; }
        public string nomlar_ce { get; set; }
        public string codean_ce { get; set; }
        public string temporada_ma { get; set; }
        public string temporada_comercial { get; set; }
        public string prenda_ma { get; set; }
        public string modelo_ma { get; set; }
        public string color_ma { get; set; }
        public string talnum_ma { get; set; }
        public decimal precio_pl { get; set; }
    }
}
