using SialStore.Helpers;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using static SialStore.ClientesView;

namespace SialStore
{
    public partial class ClienteSearchWindow : Window
    {
        public string ClienteSeleccionado { get; private set; } = string.Empty;

        private static readonly HttpClient httpClient = new HttpClient();
        public ClienteData ClienteCompletoSeleccionado { get; private set; } = null;

        // Lista interna para almacenar los clientes mostrados en el ListBox
        private List<ClienteData> clientesMostrados = new List<ClienteData>();

        public string Host = GlobalConfig.Host;
      
        public ClienteSearchWindow()
        {
            InitializeComponent();
            txtNombre.Focus();
        }

        private async void Buscar_Click(object sender, RoutedEventArgs e)
        {
            string descripcion = txtNombre.Text.Trim();

            if (string.IsNullOrEmpty(descripcion) || descripcion.Equals("Nombre cliente", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Por favor ingrese una descripción para buscar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                string url = Host + "Clientes/consultaclienteayuda";

                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var body = new { descripcion = descripcion };
                string jsonBody = JsonConvert.SerializeObject(body);
                StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await httpClient.PostAsync(url, content);

                lstResultados.Items.Clear();
                clientesMostrados.Clear();

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    dynamic result = JsonConvert.DeserializeObject(jsonResponse);

                    if (result != null && result.data != null)
                    {
                        foreach (var clienteJson in result.data)
                        {
                            ClienteData cliente = new ClienteData
                            {
                                rutcliente = clienteJson.rutcliente,
                                nombrecliente = clienteJson.nombrecliente,
                                direccioncliente = clienteJson.direccioncliente,
                                girocliente = clienteJson.girocliente,
                                comuna = clienteJson.comuna,
                                ciudad = clienteJson.ciudad,
                                fono = clienteJson.fono,
                                fax = clienteJson.fax,
                                region = clienteJson.region,
                                mail = clienteJson.mail
                            };

                            clientesMostrados.Add(cliente);
                            lstResultados.Items.Add($"{cliente.nombrecliente} - {cliente.rutcliente}");
                            
                        }

                        if (lstResultados.Items.Count == 0)
                            lstResultados.Items.Add("No se encontraron coincidencias.");
                    }
                    else
                    {
                        lstResultados.Items.Add("No se encontraron resultados.");
                    }
                }
                else
                {
                    MessageBox.Show($"Error: {response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Excepción: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void lstResultados_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            int index = lstResultados.SelectedIndex;
            if (index >= 0)
            {
                ClienteCompletoSeleccionado = clientesMostrados[index];
                this.DialogResult = true;
                this.Close();
            }
        }

        private void TxtNombre_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtNombre.Text == "Nombre cliente")
            {
                txtNombre.Text = "";
                txtNombre.Foreground = new SolidColorBrush(Colors.Black);
            }
        }

        private void TxtNombre_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                txtNombre.Text = "Nombre cliente";
                txtNombre.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280"));
            }
        }

        private void Volver_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // ✅ MÉTODOS VACÍOS PARA COMPILAR
        private void txtNombre_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Aquí puedes agregar lógica si necesitas
        }

        private void lstResultados_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Aquí puedes agregar lógica si necesitas
        }

        private void txtNombre_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Buscar_Click(txtNombre.Text,null);
                e.Handled = true;
            }
        }
    }
}
