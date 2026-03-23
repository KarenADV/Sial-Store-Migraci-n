using Newtonsoft.Json;
using SialStore.Helpers; // para usar GlobalConfig
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SialStore
{
    public partial class ClientesView : Page
    {
        private static readonly HttpClient httpClient = new HttpClient();
        public string Host = GlobalConfig.Host;
        public ClientesView()
        {
            InitializeComponent();
            tbRUT.Focus();
            
        }

        // Clase para mapear la respuesta del backend
        public class ClienteData
        {
            public string rutcliente { get; set; }
            public string nombrecliente { get; set; }
            public string direccioncliente { get; set; }
            public string girocliente { get; set; }
            public string comuna { get; set; }
            public string ciudad { get; set; }
            public string fono { get; set; }
            public string fax { get; set; }
            public string region { get; set; }
            public string mail { get; set; }

        }

        public class ClienteResponse
        {
            public string status { get; set; }
            public ClienteData data { get; set; }
        }

        private async Task ObtenerClienteAsync(string idCliente)
        {
            try
            {
                string url = Host + "Clientes/consultacliente";

                // Crear el objeto JSON que el backend espera
                var payload = new { idcliente = idCliente };
                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                // Agregar el token al header
                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                // POST al backend
                HttpResponseMessage response = await httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    var clienteResp = JsonConvert.DeserializeObject<ClienteResponse>(jsonResponse);

                    if (clienteResp != null && clienteResp.data != null)
                    {
                        // Asignar valores a los TextBoxes
                        tbRUT.Text = clienteResp.data.rutcliente;
                        tbNombre.Text = clienteResp.data.nombrecliente;
                        tbDireccion.Text = clienteResp.data.direccioncliente;
                        tbGiro.Text = clienteResp.data.girocliente;
                        tbComuna.Text = clienteResp.data.comuna;
                        tbCiudad.Text = clienteResp.data.ciudad;
                        tbFono.Text = clienteResp.data.fono;
                        tbFax.Text = clienteResp.data.fax;
                        tbMail.Text = clienteResp.data.mail;

                        
                       
                    }
                }
                else
                {
                    MessageBox.Show($"Error al obtener cliente: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Excepción: {ex.Message}");
                
            }
            
        }

        private void tbRUT_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            string textoActual = tbRUT.Text;
            int pos = tbRUT.SelectionStart;

            string nuevoTexto = textoActual.Insert(pos, e.Text);

            // máximo 9 caracteres
            if (nuevoTexto.Length > 9)
            {
                e.Handled = true;
                return;
            }

            // primeros 8 deben ser números
            if (nuevoTexto.Length <= 8)
            {
                if (!char.IsDigit(e.Text[0]))
                {
                    e.Handled = true;
                    return;
                }
            }

            if (nuevoTexto.Length == 9)
            {
                if (!char.IsLetterOrDigit(e.Text[0]))
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        private void tbRUT_TextChanged(object sender, TextChangedEventArgs e)
        {
            string t = tbRUT.Text;

            if (string.IsNullOrEmpty(t))
                return;

            // Limitar a 9 caracteres
            if (t.Length > 9)
                t = t.Substring(0, 9);

            // Validar 1–8 → números
            for (int i = 0; i < Math.Min(8, t.Length); i++)
            {
                if (!char.IsDigit(t[i]))
                {
                    t = t.Remove(i, 1);
                    tbRUT.Text = t;
                    tbRUT.SelectionStart = t.Length;
                    return;
                }
            }

            if (t.Length == 9 && !char.IsLetterOrDigit(t[8]))
            {
                t = t.Substring(0, 8);
                tbRUT.Text = t;
                tbRUT.SelectionStart = t.Length;
                return;
            }

            tbRUT.Text = t;
            tbRUT.SelectionStart = t.Length;
        }



        private void BtnConsultar_Click(object sender, RoutedEventArgs e)
        {
            // Abrimos la ventana de búsqueda
            ClienteSearchWindow ventana = new ClienteSearchWindow();
            Window parentWindow = Window.GetWindow(this);
            if (parentWindow != null)
                ventana.Owner = parentWindow;

            bool? resultado = ventana.ShowDialog();

            if (resultado == true && ventana.ClienteCompletoSeleccionado != null)
            {
                var cliente = ventana.ClienteCompletoSeleccionado;

                // Llenamos todos los TextBox del formulario
                tbRUT.Text = cliente.rutcliente;
                tbNombre.Text = cliente.nombrecliente;
                tbDireccion.Text = cliente.direccioncliente;
                tbGiro.Text = cliente.girocliente;
                tbComuna.Text = cliente.comuna;
                tbCiudad.Text = cliente.ciudad;
                tbFono.Text = cliente.fono;
                tbFax.Text = cliente.fax;
                tbMail.Text = cliente.mail;

                // Habilitar campos si quieres que el usuario pueda editarlos
                HabilitarCampos(true);
                btn_grabar.IsEnabled = true;
                btn_limpiar.IsEnabled = true;
            }
        }


        private async void BtnGrabar_Click(object sender, RoutedEventArgs e)
        {
            await GrabarClienteAsync();
        }

        private async Task GrabarClienteAsync()
        {
            try
            {
                string url = Host + "Clientes/grabarclienteCL";

                var clientePayload = new
                {
                    rutcliente = tbRUT.Text.Trim(),
                    correlativo = 0, // puedes cambiarlo si necesitas otro valor
                    nombrecliente = tbNombre.Text.Trim(),
                    direccioncliente = tbDireccion.Text.Trim(),
                    girocliente = tbGiro.Text.Trim(),
                    comuna = tbComuna.Text.Trim(),
                    ciudad = tbCiudad.Text.Trim(),
                    fono = tbFono.Text.Trim(),
                    fax = tbFax.Text.Trim(),
                    region = "13", // si quieres puedes agregar un TextBox o mantener fijo
                    mail = tbMail.Text.Trim()
                };

                string jsonPayload = JsonConvert.SerializeObject(clientePayload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                HttpResponseMessage response = await httpClient.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    // Parseamos JSON si quieres mostrar solo el mensaje
                    var result = JsonConvert.DeserializeObject<dynamic>(jsonResponse);
                    string mensaje = $"Cliente grabado correctamente:\n{result.status} - {result.message}";

                    // Mostramos el popup elegante
                    PopupMensaje popup = new PopupMensaje(mensaje);
                    popup.Owner = Window.GetWindow(this);
                    popup.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"Error al grabar cliente: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Excepción: {ex.Message}");
            }
        }
        private void AbrirPopupCliente()
        {
            ClienteSearchWindow ventana = new ClienteSearchWindow();
            Window parentWindow = Window.GetWindow(this);
            if (parentWindow != null)
                ventana.Owner = parentWindow;
            ventana.ShowDialog();
        }
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Limpiar todos los campos
            tbRUT.Text = "";
            tbNombre.Text = "";
            tbDireccion.Text = "";
            tbGiro.Text = "";
            tbComuna.Text = "";
            tbCiudad.Text = "";
            tbFono.Text = "";
            tbFax.Text = "";
            tbMail.Text = "";

            // Bloquear todos los campos excepto el RUT
            tbRUT.IsEnabled = true;
            tbNombre.IsEnabled = false;
            tbDireccion.IsEnabled = false;
            tbGiro.IsEnabled = false;
            tbComuna.IsEnabled = false;
            tbCiudad.IsEnabled = false;
            tbFono.IsEnabled = false;
            tbFax.IsEnabled = false;
            tbMail.IsEnabled = false;

            // Foco en el RUT
            tbRUT.Focus();
            btn_grabar.IsEnabled = false;
            btn_limpiar.IsEnabled = false;
        }


        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
        private void LimpiarCampos()
        {
            tbNombre.Text = "";
            tbDireccion.Text = "";
            tbComuna.Text = "";
            tbCiudad.Text = "";
            tbGiro.Text = "";
            tbFono.Text = "";
            tbFax.Text = "";
            tbMail.Text = "";
        }

        private void HabilitarCampos(bool habilitar)
        {
            tbNombre.IsEnabled = habilitar;
            tbDireccion.IsEnabled = habilitar;
            tbComuna.IsEnabled = habilitar;
            tbCiudad.IsEnabled = habilitar;
            tbGiro.IsEnabled = habilitar;
            tbFono.IsEnabled = habilitar;
            tbFax.IsEnabled = habilitar;
            tbMail.IsEnabled = habilitar;
        }

        private async void BtnBuscarRut_Click(object sender, RoutedEventArgs e)
        {
            string rut = tbRUT.Text.Trim();

            if (string.IsNullOrEmpty(rut))
            {
                MessageBox.Show("Por favor, ingresa un RUT antes de buscar.", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (string.IsNullOrEmpty(GlobalConfig.Token))
                {
                    MessageBox.Show("El token no está configurado. Inicia sesión nuevamente.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using (HttpClient client = new HttpClient())
                {
                    string url = Host + "Clientes/consultacliente";

                    // Agregar el token correctamente al header
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Replace("Bearer ", ""));

                    var requestBody = new { idcliente = rut };
                    string json = JsonConvert.SerializeObject(requestBody);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(url, content);

                    if (response.IsSuccessStatusCode)
                    {
                        string jsonResponse = await response.Content.ReadAsStringAsync();

                        dynamic cliente = JsonConvert.DeserializeObject(jsonResponse);

                        if (cliente != null && cliente.status == "OK")
                        {
                            var datos = cliente.data;

                            if (datos != null)
                            {
                                tbNombre.Text = datos.nombrecliente?.ToString() ?? "";
                                tbDireccion.Text = datos.direccioncliente?.ToString() ?? "";
                                tbComuna.Text = datos.comuna?.ToString() ?? "";
                                tbCiudad.Text = datos.ciudad?.ToString() ?? "";
                                tbGiro.Text = datos.girocliente?.ToString() ?? "";
                                tbFono.Text = datos.fono?.ToString() ?? "";
                                tbFax.Text = datos.fax?.ToString() ?? "";
                                tbMail.Text = datos.mail?.ToString() ?? "";
                            }

                            // ✅ Permitir editar los datos del cliente existente
                            HabilitarCampos(true);

                            MessageBox.Show("Cliente encontrado correctamente. Puedes editar sus datos si lo deseas.",
                                            "Información", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            // Cliente no existe → limpiar y habilitar campos
                            LimpiarCampos();
                            HabilitarCampos(true);

                            tbRUT.Text = rut; // mantener el RUT ingresado

                            MessageBox.Show("Cliente no encontrado. Puedes ingresar los datos para crearlo.",
                                            "Nuevo Cliente", MessageBoxButton.OK, MessageBoxImage.Information);
                        }

                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        MessageBox.Show("No estás autorizada. Revisa si el token es válido o ha expirado.", "Autenticación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        MessageBox.Show($"Error al consultar el cliente: {response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }

    }
}
