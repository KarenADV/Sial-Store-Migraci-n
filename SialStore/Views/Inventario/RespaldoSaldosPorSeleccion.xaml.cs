using Newtonsoft.Json;
using SialStore.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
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

namespace SialStore.Views.Inventario
{
    /// <summary>
    /// Lógica de interacción para RespaldoSaldosPorSeleccion.xaml
    /// </summary>
    public partial class RespaldoSaldosPorSeleccion : Page
    {
        private readonly HttpClient _httpClient = new HttpClient();
        public string Host = GlobalConfig.Host;
        private ObservableCollection<RespaldoItem> _listaRespaldo = new ObservableCollection<RespaldoItem>();
        private int _contadorItem = 1;
        private Dictionary<string, List<string>> filtrosSeleccionados;

        public RespaldoSaldosPorSeleccion()
        {
            InitializeComponent();
            _httpClient = new HttpClient();
            dgRespaldo.ItemsSource = _listaRespaldo;
            _ = CargarFiltrosAsync();
        }

        // =====================================================================
        //  VALIDAR INVENTARIO AL CAMBIAR TIPO O FECHA
        // =====================================================================
        private bool _isValidating = false;

        private async Task IntentarValidarInventario()
        {
            if (_isValidating) return;   // evita doble ejecución
            _isValidating = true;

            try
            {
                if (cbTipoInventario.SelectedIndex < 0)
                    return;

                if (dpFecha.SelectedDate == null)
                    return;

                DateTime fecha = dpFecha.SelectedDate.Value;

                // ============================================
                //   VALIDAR QUE NO SEA MAYOR QUE HOY
                // ============================================
                if (fecha > DateTime.Today)
                {
                    MessageBox.Show(
                        "La fecha seleccionada no puede ser mayor a la fecha actual.",
                        "Fecha inválida",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Crear formatos
                string fechaMostrada = fecha.ToString("dd/MM/yyyy");
                string fechaStr = fecha.ToString("ddMMyyyy");
                int fechaInt = int.Parse(fechaStr);

                // ============================================
                //   CONFIRMACIÓN
                // ============================================
                var result = MessageBox.Show(
                    $"¿La fecha seleccionada ({fechaMostrada}) es correcta?",
                    "Confirmar Fecha",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result != MessageBoxResult.Yes)
                    return;

                int tipoInv = cbTipoInventario.SelectedIndex + 1;

                await ValidarRespaldoAsync(tipoInv, fechaInt);
            }
            finally
            {
                await Task.Delay(300);
                _isValidating = false;
            }
        }



        private async void dpFecha_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            await IntentarValidarInventario();
        }




        // =====================================================================
        //  PETICIÓN AL SERVIDOR
        // =====================================================================

        public async Task ValidarRespaldoAsync(int tipoInventario, int fechaInventario)
        {
            string url = Host + "Inventarios/validarrespaldo";

            // Cuerpo de la petición
            var body = new ValidarRespaldo
            {
                codigolocal = GlobalConfig.Local,
                codigobodega = GlobalConfig.Bodega,
                fechainventario = fechaInventario,
                tipoinventario = tipoInventario
            };

            string jsonBody = JsonConvert.SerializeObject(body, Formatting.Indented);



            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

            // Enviar POST
            var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            // Leer respuesta
            string responseContent = await response.Content.ReadAsStringAsync();
            var wrapper = JsonConvert.DeserializeObject<RespuestaValidacion>(responseContent);

            // Mostrar resultado
            MessageBox.Show(
                wrapper.mensaje,
                wrapper.status
            );
            if (wrapper.status == "OK")
            {
                cbClase.IsEnabled = true;
                cbMarca.IsEnabled = true;
                cbLinea.IsEnabled = true;
                cbCodigo.IsEnabled = true;
                cbComercial.IsEnabled = true;
                cbTemporada.IsEnabled = true;
                cbPrenda.IsEnabled = true;
                cbGenero.IsEnabled = true;

            }
            else
            {
                cbClase.IsEnabled = false;
                cbMarca.IsEnabled = false;
                cbLinea.IsEnabled = false;
                cbCodigo.IsEnabled = false;
                cbComercial.IsEnabled = false;
                cbTemporada.IsEnabled = true;
                cbPrenda.IsEnabled = true;
                cbGenero.IsEnabled = true;
            }
        }
        private async Task CargarFiltrosAsync()
        {
            try
            {
                string url = Host.TrimEnd('/') + "/Filtros/consulta";

                // Establecer token
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GlobalConfig.Token.Trim());

                // Si la API realmente espera un POST sin cuerpo, pon un StringContent vacío
                var response = await _httpClient.PostAsync(url, new StringContent("", Encoding.UTF8, "application/json"));

                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<RespuestaFiltros>(json);

                if (data?.filtros == null)
                    return;

                // Poblar ComboBoxes en el hilo de UI
                Application.Current.Dispatcher.Invoke(() =>
                {
                    cbClase.ItemsSource = data.filtros.clase_ma;
                    cbMarca.ItemsSource = data.filtros.marca_ma;
                    cbLinea.ItemsSource = data.filtros.linea_ma;
                    cbComercial.ItemsSource = data.filtros.temporada_comercial;
                    cbCodigo.ItemsSource = data.filtros.linea_ma;
                    cbGenero.ItemsSource = data.filtros.genero_ma;
                    cbTemporada.ItemsSource = data.filtros.temporada_ma;
                    cbPrenda.ItemsSource = data.filtros.prenda_ma;

                    // Si quieres también poblar “prenda_ma”:
                    // cbPrenda.ItemsSource = data.filtros.prenda_ma;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando filtros: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // =====================================================================
        //  BOTONES
        // =====================================================================

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            // Validaciones
            if (cbClase.SelectedItem == null ||
                cbMarca.SelectedItem == null ||
                cbLinea.SelectedItem == null ||
                cbPrenda.SelectedItem == null ||
                cbTemporada.SelectedItem == null ||
                cbGenero.SelectedItem == null ||
                cbComercial.SelectedItem == null)
            {
                MessageBox.Show("Debe seleccionar todos los filtros antes de agregar.");
                return;
            }

            // Crear objeto con contador automático
            var nuevoItem = new RespaldoItem
            {
                Item = _contadorItem.ToString(),       // ← contador automático
                Clase = cbClase.SelectedItem.ToString(),
                Marca = cbMarca.SelectedItem.ToString(),
                Linea = cbLinea.SelectedItem.ToString(),
                TempComercial = cbComercial.SelectedItem.ToString(),
                CodModelo = cbCodigo.SelectedItem.ToString(),
            };

            // Agregar al DataGrid
            _listaRespaldo.Add(nuevoItem);

            // Aumentar contador para el siguiente ítem
            _contadorItem++;

            cbClase.SelectedIndex = -1;
            cbMarca.SelectedIndex = -1;
            cbLinea.SelectedIndex = -1;
            cbComercial.SelectedIndex = -1;
            cbCodigo.SelectedIndex = -1;
        }


        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            CloseFormHelper.CerrarPagina();
        }


        // =====================================================================
        //  CLASES DE MODELO
        // =====================================================================

        public class ValidarRespaldo
        {
            public int codigolocal { get; set; }
            public int codigobodega { get; set; }
            public int fechainventario { get; set; }
            public int tipoinventario { get; set; }
        }

        public class RespuestaValidacion
        {
            public string status { get; set; }
            public string mensaje { get; set; }
        }

        public class RespaldoItem
        {
            public string Item { get; set; }
            public string Clase { get; set; }
            public string Marca { get; set; }
            public string Linea { get; set; }
            public string TempComercial { get; set; }
            public string CodModelo { get; set; }
        }
        public class RespuestaFiltros
        {
            public Filtros filtros { get; set; }
        }

        public class Filtros
        {
            public List<string> clase_ma { get; set; }
            public List<string> marca_ma { get; set; }
            public List<string> linea_ma { get; set; }
            public List<string> temporada_ma { get; set; }
            public List<string> temporada_comercial { get; set; }
            public List<string> prenda_ma { get; set; }
            public List<string> genero_ma { get; set; }
        }
    }
}
