using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SialStore
{
    public partial class FpagosView : Page
    {
        private readonly HttpClient httpClient = new HttpClient();
        public string Host = GlobalConfig.Host;

        public FpagosView()
        {
            InitializeComponent();
            txtCodigo.Focus();
        }

        private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                string input = txtCodigo.Text.Trim();
                object filtro;

                // Si el TextBox está vacío o contiene el placeholder, traer todos
                if (string.IsNullOrEmpty(input) || input == "Código")
                {
                    filtro = new { formapago = 0 };
                }
                else if (int.TryParse(input, out int codigo))
                {
                    filtro = new { formapago = codigo };
                }
                else
                {
                    MessageBox.Show("Ingrese un número válido para el código.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string jsonFiltro = JsonSerializer.Serialize(filtro);
                var content = new StringContent(jsonFiltro, System.Text.Encoding.UTF8, "application/json");

                string url = Host + "FormasPagos/consulta";
                HttpResponseMessage response = await httpClient.PostAsync(url, content);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ResponseFpagos>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                dgFormasPago.ItemsSource = result?.data ?? new List<FormaPago>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar formas de pago: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }
        private void tbBuscar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {  
                // Bloquear si no es número
            if (!e.Text.All(char.IsDigit))
            {
                e.Handled = true;
            }
        }

        private void txtCodigo_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnBuscar_Click(btn_buscar, null);
                e.Handled = true;
            }
        }
    }

    public class FormaPago
    {
        public int codigo { get; set; }
        public string nombre { get; set; }
        public string analisis { get; set; }
        public string banco { get; set; }
        public int tipo { get; set; }
        public int posintegrado { get; set; }
        public string marcatarjeta { get; set; }
    }

    public class ResponseFpagos
    {
        public string status { get; set; }
        public List<FormaPago> data { get; set; }
    }
}
