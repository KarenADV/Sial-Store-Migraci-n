using SialStore.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using ClosedXML.Excel;
using Microsoft.Win32;
using System.Linq;
using System.Windows.Input;

namespace SialStore
{
    public partial class ConsultaSaldosView : Page
    {
        private readonly HttpClient client = new HttpClient();
        private List<SaldosResponseItem> allSaldos = new List<SaldosResponseItem>();
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public ConsultaSaldosView()
        {
            InitializeComponent();
            txtCodigo.Focus();
        }

        private async void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            await ConsultarSaldosAsync(txtCodigo.Text);
        }
        private async Task ConsultarSaldosAsync(string codigo)
        {
            try
            {
                LoadingIndicatorPanel.Visibility = Visibility.Visible;

                var requestData = new Dictionary<string, object>
                {
                    ["local"] = LOCAL,
                    ["codigo"] = codigo.Trim()
                };

                string json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                HttpResponseMessage response = await client.PostAsync(
                    Host + "Stock/saldo", content);

                response.EnsureSuccessStatusCode();

                string result = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonConvert.DeserializeObject<SaldosResponse>(result);

                if (apiResponse.status == "OK" && apiResponse.data != null)
                {
                    allSaldos = apiResponse.data;
                    dgSaldos.ItemsSource = allSaldos;
                }
                else
                {
                    dgSaldos.ItemsSource = null;
                    MessageBox.Show("No se encontraron registros.", "Aviso",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar saldos:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingIndicatorPanel.Visibility = Visibility.Collapsed;
                btn_limpiar.IsEnabled = true;
                btn_exportar.IsEnabled = true;
            }
        }

        private void BtnExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (allSaldos == null || !allSaldos.Any())
                {
                    MessageBox.Show("No hay registros para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Archivo Excel (*.xlsx)|*.xlsx",
                    FileName = "Saldos.xlsx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.Worksheets.Add("Saldos");
                        var propiedades = typeof(SaldosResponseItem).GetProperties();

                        for (int i = 0; i < propiedades.Length; i++)
                        {
                            ws.Cell(1, i + 1).Value = propiedades[i].Name;
                        }

                        int fila = 2;
                        foreach (var s in allSaldos)
                        {
                            for (int col = 0; col < propiedades.Length; col++)
                            {
                                ws.Cell(fila, col + 1).Value = propiedades[col].GetValue(s)?.ToString() ?? "";
                            }
                            fila++;
                        }

                        ws.Columns().AdjustToContents();
                        workbook.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Saldos exportados correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void BtnAyudaDescripcion_Click(object sender, RoutedEventArgs e)
        {
            // Abrir ventana de ayuda existente
        }

        private void BtnLimpiar_click(object sender, RoutedEventArgs e)
        {
            dgSaldos.ItemsSource = null;
            btn_limpiar.IsEnabled = false;
            btn_exportar.IsEnabled = false;
        }
        // 🔹 Buscar por Código de Barra
        private async void BtnBuscarPorBarra_Click(object sender, RoutedEventArgs e)
        {
            var popup = new PopupBarraView();
            popup.Owner = Application.Current.MainWindow;

            if (popup.ShowDialog() == true)
            {
                string barra = popup.CodigoBarraIngresado;
                if (!string.IsNullOrWhiteSpace(barra))
                {
                    // Colocamos el código en el TextBox
                    txtCodigo.Text = barra;

                    // Opcional: ejecutar la consulta automáticamente
                    BtnConsultar_Click(null, null);
                }
            }
        }

        // 🔹 Buscar por Descripción
        private void BtnBuscarPorDescripcion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Pasar el token global a la ventana de ayuda
                var ayudaDescripcion = new AyudaDescripcionView(GlobalConfig.Token)
                {
                    Owner = Application.Current.MainWindow
                };

                if (ayudaDescripcion.ShowDialog() == true)
                {
                    var producto = ayudaDescripcion.ProductoSeleccionado;

                    if (producto != null)
                    {
                        // Solo colocamos el código en el TextBox de consulta
                        txtCodigo.Text = producto.codigointerno.ToString();

                        // Solo para depuración (puedes quitarlo luego)
                        MessageBox.Show(
                            $"Producto seleccionado:\n\n" +
                            $"Código interno: {producto.codigointerno}\n" +
                            $"Nombre: {producto.nombreproducto}\n" +
                            $"Modelo: {producto.modelo}\n" +
                            $"Color: {producto.color}",
                            "Producto elegido",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        // Ejecutar automáticamente la consulta
                        BtnConsultar_Click(null, null);
                    }
                    else
                    {
                        MessageBox.Show("No se seleccionó ningún producto.",
                                        "Atención", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir la ayuda de descripción:\n{ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void txtCodigo_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await ConsultarSaldosAsync(txtCodigo.Text);
                e.Handled = true;
            }
        }
    }


    public class SaldosResponse
    {
        public string status { get; set; }
        public List<SaldosResponseItem> data { get; set; }
    }

    public class SaldosResponseItem
    {
        public int local { get; set; }
        public string codigo { get; set; }
        public string disponible { get; set; }
        public string costopromedio { get; set; }
        public string fecharecepcion { get; set; }
        public string fechaultimaventa { get; set; }
    }
}
