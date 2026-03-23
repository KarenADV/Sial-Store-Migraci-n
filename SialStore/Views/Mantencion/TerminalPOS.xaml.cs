using SialStore;
using SialStore.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SialStore.Views
{
    public partial class TerminalPOS : Page
    {
        public string Host = GlobalConfig.Host;
        public int LOCAL = GlobalConfig.Local;
        public TerminalPOS()
        {
            InitializeComponent();
            tbNumeroCaja.Focus();
            BtnGrabar.IsEnabled = false;
            BtnEliminar.IsEnabled = false;
            Btn_Limpiar.IsEnabled = false;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await CargarTerminalesAsync();
        }

        private async Task CargarTerminalesAsync()
        {
            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    string url = Host + "CajasPos";

                    httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                    var response = await httpClient.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    string json = await response.Content.ReadAsStringAsync();
                    var data = JsonConvert.DeserializeObject<TerminalResponse>(json);

                    if (data?.rows != null)
                    {
                        dgTerminales.ItemsSource = data.rows;
                    }
                    else
                    {
                        MessageBox.Show("No se encontraron datos.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al obtener datos: " + ex.Message);
            }
        }

        public class TerminalPos
        {
            public int nlocaL_POS { get; set; }
            public int ncajA_POS { get; set; }
            public int estadO_POS { get; set; }
            public string iP_POS { get; set; } = string.Empty;

            public int NumeroCaja => ncajA_POS;
            public string IpPos => iP_POS;
            public string Estado => estadO_POS == 1 ? "Activo" : estadO_POS == 0 ? "Inactivo" : "Eliminado";
        }

        public class TerminalResponse
        {
            public string status { get; set; } = string.Empty;
            public List<TerminalPos> rows { get; set; } = new();
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(tbNumeroCaja.Text))
                {
                    MessageBox.Show("Por favor ingrese el número de caja.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(tbNumeroCaja.Text, out int nCaja))
                {
                    MessageBox.Show("El número de caja debe ser un número válido.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Obtener el estado numérico del ComboBox
                if (cbEstado.SelectedItem is not ComboBoxItem selectedEstadoItem ||
                    !int.TryParse(selectedEstadoItem.Tag.ToString(), out int estado))
                {
                    MessageBox.Show("Seleccione un estado válido.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                

                string url = $"{Host}CajasPos/{LOCAL}/{nCaja}";

                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                    var data = new
                    {
                        numero_caja = nCaja,
                        ip_pos = tbIpPos.Text,
                        estadO_POS = estado
                    };

                    string json = JsonConvert.SerializeObject(data);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    // Intentar crear (POST)
                    var response = await httpClient.PostAsync(url, content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Caja agregada correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                        await CargarTerminalesAsync();

                        tbNumeroCaja.Clear();
                        tbIpPos.Clear();
                        cbEstado.SelectedIndex = -1;
                        dgTerminales.SelectedItem = null;
                    }
                    else
                    {
                        string errorMsg = await response.Content.ReadAsStringAsync();

                        // 💡 Verificar si el error es por caja existente (puede depender del backend)
                        if (response.StatusCode == System.Net.HttpStatusCode.Conflict ||
                            errorMsg.Contains("ya existe", StringComparison.OrdinalIgnoreCase))
                        {
                            var result = MessageBox.Show(
                                "Ya existe una caja con ese número. ¿Desea actualizarla?",
                                "Caja existente",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Question
                            );

                            if (result == MessageBoxResult.Yes)
                            {
                                // Hacer PUT (actualización)
                                var putResponse = await httpClient.PutAsync(url, content);

                                if (putResponse.IsSuccessStatusCode)
                                {
                                    MessageBox.Show("Caja actualizada correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                                    await CargarTerminalesAsync();

                                    tbNumeroCaja.Clear();
                                    tbIpPos.Clear();
                                    cbEstado.SelectedIndex = -1;
                                    dgTerminales.SelectedItem = null;
                                }
                                else
                                {
                                    string putError = await putResponse.Content.ReadAsStringAsync();
                                    MessageBox.Show($"Error al actualizar caja:\n{putResponse.StatusCode}\n{putError}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                        else
                        {
                            MessageBox.Show($"Error al agregar caja:\n{response.StatusCode}\n{errorMsg}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error inesperado: {ex.Message}", "Excepción", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void dgTerminales_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgTerminales.SelectedItem is TerminalPos selectedCaja)
            {
                tbNumeroCaja.Text = selectedCaja.ncajA_POS.ToString();
                tbIpPos.Text = selectedCaja.iP_POS;

                cbEstado.SelectedItem = cbEstado.Items
                    .Cast<ComboBoxItem>()
                    .FirstOrDefault(i => i.Tag.ToString() == selectedCaja.estadO_POS.ToString());

                BtnEliminar.IsEnabled = true;
            }
        }

        private  void Limpiar_Click(object sender, RoutedEventArgs e)
        {
            tbNumeroCaja.Clear();
            tbIpPos.Clear();
            cbEstado.SelectedIndex = -1;
            dgTerminales.SelectedItem = null;

            tbNumeroCaja.Focus();
            cbEstado.SelectedIndex = 0;

            BtnEliminar.IsEnabled = false;
        }

        // 🗑️ Método del botón "Eliminar"
        private async void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgTerminales.SelectedItem is not TerminalPos selectedCaja)
            {
                MessageBox.Show("Seleccione una caja para eliminar.", "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirmar = MessageBox.Show($"¿Está seguro de eliminar la caja N° {selectedCaja.ncajA_POS}?",
                                            "Confirmar eliminación",
                                            MessageBoxButton.YesNo,
                                            MessageBoxImage.Warning);

            if (confirmar != MessageBoxResult.Yes)
                return;

            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    string url = $"{Host}CajasPos/{selectedCaja.nlocaL_POS}/{selectedCaja.ncajA_POS}";

                    httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                    var response = await httpClient.DeleteAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Caja eliminada correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                        await CargarTerminalesAsync();

                        tbNumeroCaja.Clear();
                        tbIpPos.Clear();
                        cbEstado.SelectedIndex = -1;

                    }
                    else
                    {
                        string msg = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Error al eliminar caja:\n{msg}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar: " + ex.Message, "Excepción", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void tbNumeroCaja_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                tbIpPos.Focus();
                e.Handled = true; // evita que el Enter haga otra cosa
            }
        }

        private void tbIpPos_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                cbEstado.Focus();
                e.Handled = true;
            }
        }

        

        private void ValidarCampos(object sender, TextChangedEventArgs e)
        {
                BtnGrabar.IsEnabled=
                !string.IsNullOrWhiteSpace(tbNumeroCaja.Text) &&
                !string.IsNullOrWhiteSpace(tbIpPos.Text);

                Btn_Limpiar.IsEnabled =
                !string.IsNullOrWhiteSpace(tbNumeroCaja.Text) &&
                !string.IsNullOrWhiteSpace(tbIpPos.Text);
        }
    }
}
