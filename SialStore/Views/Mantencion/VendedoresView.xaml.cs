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
    public partial class VendedoresView : Page
    {
        private readonly HttpClient httpClient = new HttpClient();
        public string Host = GlobalConfig.Host;
        private bool soloNumeros = false;
        public VendedoresView()
        {
            InitializeComponent();
            tbBuscar.Focus();
        }

        private async void BtnListar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string input = tbBuscar.Text.Trim();

                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                // Crear filtro dinámico
                object filtro;

                if (string.IsNullOrEmpty(input))
                {
                    // Si no hay filtros, enviamos valores neutros para traer toda la data
                    filtro = new { codigovendedor = 0, nombrevendedor = "" };
                }
                else if (chkPorCodigo.IsChecked == true)
                {
                    if (!int.TryParse(input, out int cod))
                    {
                        MessageBox.Show("Ingrese un número válido para buscar por código.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    filtro = new { codigovendedor = cod, nombrevendedor = "" };
                }
                else
                {
                    filtro = new { codigovendedor = 0, nombrevendedor = input };
                }

                string jsonFiltro = JsonSerializer.Serialize(filtro);
                var content = new StringContent(jsonFiltro, System.Text.Encoding.UTF8, "application/json");

                string url = Host + "Vendedores/consulta";

                HttpResponseMessage response = await httpClient.PostAsync(url, content);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ResponseVendedores>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                dgVendedores.ItemsSource = result?.data ?? new List<Vendedor>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al consultar vendedores: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
        private void chkPorCodigo_Checked(object sender, RoutedEventArgs e)
        {
            lblNombre.Text = "Código:";
            soloNumeros = true;
            tbBuscar.Text = "";
            tbBuscar.Focus();// Limpia si quieres
        }

        private void chkPorCodigo_Unchecked(object sender, RoutedEventArgs e)
        {
            lblNombre.Text = "Nombre:";
            soloNumeros = false;
            tbBuscar.Text = "";
            tbBuscar.Focus();
        }
        private void tbBuscar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (soloNumeros)
            {
                // Bloquear si no es número
                if (!e.Text.All(char.IsDigit))
                {
                    e.Handled = true;
                }
            }

            else
            {
                if (!e.Text.All(c => char.IsLetter(c) || c == ' '))
                {
                    e.Handled = true;
                }
            }
        }


        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

        private void tbBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnListar_Click(btn_Listar, null);
                e.Handled = true;
            }
        }

    }

    public class Vendedor
    {
        public int codigovendedor { get; set; }
        public string nombrevendedor { get; set; }
    }

    public class ResponseVendedores
    {
        public string status { get; set; }
        public List<Vendedor> data { get; set; }
    }
}
