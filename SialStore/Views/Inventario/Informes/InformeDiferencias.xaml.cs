using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace SialStore.Views.Inventario.Informes
{
    public partial class InformeDiferencias : Page
    {
        string Host = GlobalConfig.Host;
        int LOCAL = GlobalConfig.Local;
        int BODEGA = GlobalConfig.Bodega;
        string Token = GlobalConfig.Token;
        public class DiferenciaRequest
        {
            public int codigolocal { get; set; }
            public string tipoinforme { get; set; } // "A" o "D"
        }

        public class RespuestaWS<T>
        {
            public string status { get; set; }
            public int registros { get; set; }
            public T data { get; set; }
            public string mensaje { get; set; }
        }

        public class RespuestaAcumulado
        {
            public string categoria { get; set; }
            public int teorico { get; set; }
            public int fisico { get; set; }
            public int diferencia { get; set; }
            public long teoricovalorizado { get; set; }
            public long fisicovalorizado { get; set; }
        }

        public class RespuestaDetallado
        {
            public string codigointerno { get; set; }
            public string nombreproducto { get; set; }
            public string codigobarra { get; set; }
            public double cantidadrespaldo { get; set; }
            public double cantidadcontada { get; set; }
            public double diferencia { get; set; }
            public double costo { get; set; }
            public double precio { get; set; }
            public string codigocategoria { get; set; }
            public bool EsTotal { get; set; }
        }

        public InformeDiferencias()
        {
            InitializeComponent();
            rbAcumulado.IsChecked = true;
        }

        private DiferenciaRequest CrearRequest()
        {
            return new DiferenciaRequest
            {
                codigolocal = LOCAL,
                tipoinforme = rbAcumulado.IsChecked == true ? "A" : "D"
            };
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void btn_ExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "InformeDiferencias.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                ExcelExporter.ExportDataGridToExcel(dgSaldosFecha, dialog.FileName);
                MessageBox.Show("Archivo exportado correctamente.");
            }

        }

        private async void btnConsultar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadingIndicatorPanel.Visibility = Visibility.Visible;
                dgSaldosFecha.ItemsSource = null;
                dgSaldosFecha.Columns.Clear();

                var request = CrearRequest();
                string json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                string url = Host + "Inventarios/informediferencias";

                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", GlobalConfig.Token);

                    var response = await client.PostAsync(url, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Error del servidor: " + response.StatusCode);
                        return;
                    }

                    var jsonResult = await response.Content.ReadAsStringAsync();

                    if (request.tipoinforme == "A")
                    {
                        var result = JsonConvert.DeserializeObject<RespuestaWS<List<RespuestaAcumulado>>>(jsonResult);

                        if (result.status != "OK")
                        {
                            MessageBox.Show(result.mensaje, "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        ConstruirGridAcumulado();
                        dgSaldosFecha.ItemsSource = result.data;
                    }
                    else
                    {
                        var result = JsonConvert.DeserializeObject<RespuestaWS<List<RespuestaDetallado>>>(jsonResult);

                        if (result.status != "OK")
                        {
                            MessageBox.Show(result.mensaje, "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        var data = result.data;

                        // Normalizar datos numéricos
                        foreach (var x in data)
                        {
                            x.cantidadrespaldo = Convert.ToDouble(x.cantidadrespaldo);
                            x.cantidadcontada = Convert.ToDouble(x.cantidadcontada);
                            x.diferencia = Convert.ToDouble(x.diferencia);
                            x.costo = Convert.ToDouble(x.costo);
                            x.precio = Convert.ToDouble(x.precio);
                        }

                        // Fila total
                        var total = new RespuestaDetallado
                        {
                            codigointerno = "TOTAL",
                            nombreproducto = "",
                            codigobarra = "",
                            cantidadrespaldo = data.Sum(x => x.cantidadrespaldo),
                            cantidadcontada = data.Sum(x => x.cantidadcontada),
                            diferencia = data.Sum(x => x.diferencia),
                            costo = data.Sum(x => x.costo * x.cantidadrespaldo),
                            precio = data.Sum(x => x.precio * x.cantidadcontada),
                            codigocategoria = "",
                            EsTotal = true
                        };

                        data.Add(total);

                        ConstruirGridDetallado();
                        dgSaldosFecha.ItemsSource = data;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
            }
        }


        private void ConstruirGridAcumulado()
        {
            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Categoría",
                Binding = new Binding("categoria")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Teórico",
                Binding = new Binding("teorico")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Físico",
                Binding = new Binding("fisico")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Diferencia",
                Binding = new Binding("diferencia")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Teórico Valorizado",
                Binding = new Binding("teoricovalorizado") { StringFormat = "N0" }
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Físico Valorizado",
                Binding = new Binding("fisicovalorizado") { StringFormat = "N0" }
            });
        }


        private void ConstruirGridDetallado()
        {
            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "SKU",
                Binding = new Binding("codigointerno")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Descripción",
                Binding = new Binding("nombreproducto")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Código Barra",
                Binding = new Binding("codigobarra")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Teórico",
                Binding = new Binding("cantidadrespaldo")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Físico",
                Binding = new Binding("cantidadcontada")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Diferencia",
                Binding = new Binding("diferencia")
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Costo",
                Binding = new Binding("costo") { StringFormat = "N0" }
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Precio",
                Binding = new Binding("precio") { StringFormat = "N0" }
            });

            dgSaldosFecha.Columns.Add(new DataGridTextColumn
            {
                Header = "Categoría",
                Binding = new Binding("codigocategoria")
            });
        }

    }
}
