using Inventario.Core.DTOs.Requisicion;
using Inventario.Core.Services.Adq_Serv.OrdenesCompra;
using Inventario.Desktop.ViewModels.EconomicosViewModel.InfoEconomico;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;


namespace Inventario.Desktop.ViewModels.AdqServ.OrdenesCompra
{
    public class BuscarOCViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public ICommand VerExcelOCCommand { get; }
        public ICommand DescargarExcelOCCommand { get; }
        public ICommand VerExcelReqCommand { get; }
        public ICommand DescargarExcelReqCommand { get; }
        public ICommand LiquidarOCCommand { get; }

        private bool _isResetting = false;

        private string _busquedaUbicacion = string.Empty;
        private string _busquedaIdRequisicion = string.Empty;
        private string _busquedaEmpresa = string.Empty;
        private string _busquedaProveedor = string.Empty;
        private string _busquedaNoCotizacion = string.Empty;

        private ObservableCollection<Data.Models.OrdenesCompra> _ordenesCompra = new();
        public ObservableCollection<Data.Models.OrdenesCompra> OrdenesCompra
        {
            get => _ordenesCompra;
            set { _ordenesCompra = value; OnPropertyChanged(); }
        }

        public ICollectionView VistaOC { get; }

        public ICommand LimpiarFiltrosCommand { get; }
        public ICommand VerExcelCommand { get; }

        private Data.Models.OrdenesCompra? _ordenCompraSeleccionada;
        public Data.Models.OrdenesCompra? OrdenCompraSeleccionada
        {
            get => _ordenCompraSeleccionada;
            set { _ordenCompraSeleccionada = value; OnPropertyChanged(); }
        }

        private Data.Models.OrdenesCompra? _ocSeleccionada;
        public Data.Models.OrdenesCompra? OcSeleccionada
        {
            get => _ocSeleccionada;
            set { _ocSeleccionada = value; OnPropertyChanged(); }
        }

        private Dictionary<string, bool> _estadosUbicacion = new();
        private Dictionary<string, bool> _estadosEmpresa = new();
        private Dictionary<string, bool> _estadosIdRequisicion = new();
        private Dictionary<string, bool> _estadosProveedor = new();
        private Dictionary<string, bool> _estadosNoCotizacion = new();

        public ObservableCollection<OpcionFiltroCheckbox> FiltroUbicacionOpciones { get; set; } = new();
        public ObservableCollection<OpcionFiltroCheckbox> FiltroIdRequisicionOpciones { get; set; } = new();
        public ObservableCollection<OpcionFiltroCheckbox> FiltroEmpresaOpciones { get; set; } = new();
        public ObservableCollection<OpcionFiltroCheckbox> FiltroProveedorOpciones { get; set; } = new();
        public ObservableCollection<OpcionFiltroCheckbox> FiltroNoCotizacionOpciones { get; set; } = new();
        public event EventHandler? RecargaBusqueda;
        private readonly Action _onRecargarBusqueda;
        public string BusquedaUbicacion
        {
            get => _busquedaUbicacion;
            set { _busquedaUbicacion = value; OnPropertyChanged(); FiltrarListaCheckboxes(FiltroUbicacionOpciones, _busquedaUbicacion); }
        }

        public string BusquedaIdRequisicion
        {
            get => _busquedaIdRequisicion;
            set { _busquedaIdRequisicion = value; OnPropertyChanged(); FiltrarListaCheckboxes(FiltroIdRequisicionOpciones, _busquedaIdRequisicion); }
        }

        public string BusquedaEmpresa
        {
            get => _busquedaEmpresa;
            set { _busquedaEmpresa = value; OnPropertyChanged(); FiltrarListaCheckboxes(FiltroEmpresaOpciones, _busquedaEmpresa); }
        }

        public string BusquedaProveedor
        {
            get => _busquedaProveedor;
            set { _busquedaProveedor = value; OnPropertyChanged(); FiltrarListaCheckboxes(FiltroProveedorOpciones, _busquedaProveedor); }
        }

        public string BusquedaNoCotizacion
        {
            get => _busquedaNoCotizacion;
            set { _busquedaNoCotizacion = value; OnPropertyChanged(); FiltrarListaCheckboxes(FiltroNoCotizacionOpciones, _busquedaNoCotizacion); }
        }

        public Action<string>? RecargarOCAction { get; set; }

        private readonly OrdenCompraService _ocService;
        private readonly IServiceScopeFactory _scopeFactory;

        public BuscarOCViewModel(
            OrdenCompraService ocService,
            IServiceScopeFactory scopeFactory,
            Action? onRecargarBusqueda = null)
        {
            _ocService = ocService ?? throw new ArgumentNullException(nameof(ocService));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

            VerExcelCommand = new RelayCommand(_ => AbrirArchivoExcel());
            LimpiarFiltrosCommand = new RelayCommand(_ => LimpiarFiltros());

            VistaOC = CollectionViewSource.GetDefaultView(OrdenesCompra);
            VistaOC.Filter = FiltroEjecucion;

            LiquidarOCCommand = new RelayCommand(async obj => await EjecutarLiquidarAsync(obj));

            VerExcelOCCommand = new RelayCommand(param => AbrirExcelFila(param as Data.Models.OrdenesCompra, esRequisicion: false));
            DescargarExcelOCCommand = new RelayCommand(param => DescargarExcelFila(param as Data.Models.OrdenesCompra, esRequisicion: false));
            VerExcelReqCommand = new RelayCommand(param => AbrirExcelFila(param as Data.Models.OrdenesCompra, esRequisicion: true));
            DescargarExcelReqCommand = new RelayCommand(param => DescargarExcelFila(param as Data.Models.OrdenesCompra, esRequisicion: true));
            VerExcelCommand = VerExcelOCCommand;

            _ = CargarTodasOrdenesCompraAsync();
        }

        private async Task EjecutarLiquidarAsync(object? parametro)
        {
            var orden = parametro as Data.Models.OrdenesCompra
                        ?? OrdenCompraSeleccionada
                        ?? OcSeleccionada;

            if (orden == null)
            {
                MessageBox.Show("Por favor seleccione una orden de compra para liquidar.",
                                "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var resultado = MessageBox.Show($"¿Está seguro de liquidar la orden de compra {orden.IdOrdenCompra}?",
                                            "Confirmación", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (resultado != MessageBoxResult.Yes)
                return;

            try
            {
                await _ocService.LiquidarOCAsync(orden.IdOrdenCompra);

                MessageBox.Show("La orden de compra ha sido liquidada exitosamente.",
                                "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                await CargarTodasOrdenesCompraAsync();
                RecargaBusqueda?.Invoke(this, EventArgs.Empty);
                _onRecargarBusqueda?.Invoke();
                RecargarOCAction?.Invoke(orden.IdOrdenCompra.ToString() ?? string.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al liquidar: {ex.Message}",
                                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AbrirExcelFila(Data.Models.OrdenesCompra? fila, bool esRequisicion)
        {
            try
            {
                var oc = fila ?? OrdenCompraSeleccionada;
                if (oc == null)
                {
                    MessageBox.Show("Seleccione un registro de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string? nombreArchivo = esRequisicion ? oc.ArchivoReq : oc.ArchivoOrdenCompra;
                if (string.IsNullOrWhiteSpace(nombreArchivo))
                {
                    MessageBox.Show(esRequisicion
                        ? "La requisición no tiene archivo Excel asociado."
                        : "La orden de compra no tiene archivo Excel asociado.",
                        "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (esRequisicion)
                    _ocService.DescargarYAbrirArchivoExcelRequisicion(nombreArchivo);
                else
                    _ocService.DescargarYAbrirArchivoExcelOrdenCompra(nombreArchivo);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir el archivo Excel:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DescargarExcelFila(Data.Models.OrdenesCompra? fila, bool esRequisicion)
        {
            try
            {
                var oc = fila ?? OrdenCompraSeleccionada;
                if (oc == null)
                {
                    MessageBox.Show("Seleccione un registro de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string? nombreArchivo = esRequisicion ? oc.ArchivoReq : oc.ArchivoOrdenCompra;
                if (string.IsNullOrWhiteSpace(nombreArchivo))
                {
                    MessageBox.Show(esRequisicion
                        ? "La requisición no tiene archivo Excel para descargar."
                        : "La orden de compra no tiene archivo Excel para descargar.",
                        "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel Files (*.xlsx)|*.xlsx|Todos los archivos (*.*)|*.*",
                    FileName = Path.GetFileName(nombreArchivo)
                };

                if (dialog.ShowDialog() == true)
                {
                    _ocService.DescargarArchivoPorFtp(nombreArchivo, esRequisicion, dialog.FileName);
                    MessageBox.Show("Archivo descargado correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al descargar el archivo Excel:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public async Task CargarTodasOrdenesCompraAsync()
        {
            try
            {
                var datosOC = await _ocService.ObtenerOrdenesCompra();

                OrdenesCompra.Clear();
                foreach (var dato in datosOC)
                {
                    OrdenesCompra.Add(dato);
                }

                RecalcularOpcionesFiltros();
                VistaOC.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"StackTrace: {ex.StackTrace}\n\nMensaje: {ex.Message}", "Depuración de Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool FiltroEjecucion(object item)
        {
            if (item is not Data.Models.OrdenesCompra oc) return false;

            bool resultado = true;

            var ubicacionesSeleccionadas = _estadosUbicacion.Where(x => x.Value).Select(x => x.Key).ToList();
            if (ubicacionesSeleccionadas.Any())
            {
                resultado = resultado && !string.IsNullOrEmpty(oc.Ubicacion) && ubicacionesSeleccionadas.Contains(oc.Ubicacion);
            }

            var idRequisicionesSeleccionadas = _estadosIdRequisicion.Where(x => x.Value).Select(x => x.Key).ToList();
            if (idRequisicionesSeleccionadas.Any())
            {
                resultado = resultado && !string.IsNullOrEmpty(oc.IdRequisicion) && idRequisicionesSeleccionadas.Contains(oc.IdRequisicion);
            }

            var empresasSeleccionadas = _estadosEmpresa.Where(x => x.Value).Select(x => x.Key).ToList();
            if (empresasSeleccionadas.Any())
            {
                resultado = resultado && !string.IsNullOrEmpty(oc.Empresa) && empresasSeleccionadas.Contains(oc.Empresa);
            }

            var proveedoresSeleccionados = _estadosProveedor.Where(x => x.Value).Select(x => x.Key).ToList();
            if (proveedoresSeleccionados.Any())
            {
                resultado = resultado && !string.IsNullOrEmpty(oc.Proveedor) && proveedoresSeleccionados.Contains(oc.Proveedor);
            }

            var cotizacionesSeleccionadas = _estadosNoCotizacion.Where(x => x.Value).Select(x => x.Key).ToList();
            if (cotizacionesSeleccionadas.Any())
            {
                resultado = resultado && !string.IsNullOrEmpty(oc.NoCotizacion) && cotizacionesSeleccionadas.Contains(oc.NoCotizacion);
            }

            return resultado;
        }

        private void RecalcularOpcionesFiltros(string? columnaExcluida = null)
        {
            if (_isResetting) return;
            _isResetting = true;

            var itemsVisibles = OrdenesCompra.Where(FiltroEjecucion).ToList();

            if (columnaExcluida != "UBICACION")
            {
                var visibles = itemsVisibles.Select(e => e.Ubicacion).Where(u => !string.IsNullOrEmpty(u)).Distinct().ToList();
                FiltroUbicacionOpciones.Clear();
                var aMostrar = _estadosUbicacion.Where(x => x.Value).Select(x => x.Key).Union(visibles).OrderBy(x => x);
                foreach (var ub in aMostrar)
                {
                    _estadosUbicacion.TryAdd(ub, false);
                    FiltroUbicacionOpciones.Add(new OpcionFiltroCheckbox
                    {
                        Nombre = ub,
                        IsChecked = _estadosUbicacion[ub],
                        AlCambiarSeleccion = () => NotificarCheckboxCambiadoTexto("UBICACION", ub)
                    });
                }
                FiltrarListaCheckboxes(FiltroUbicacionOpciones, BusquedaUbicacion);
            }

            if (columnaExcluida != "IDREQUISICION")
            {
                var visibles = itemsVisibles.Select(e => e.IdRequisicion).Where(u => !string.IsNullOrEmpty(u)).Distinct().ToList();
                FiltroIdRequisicionOpciones.Clear();
                var aMostrar = _estadosIdRequisicion.Where(x => x.Value).Select(x => x.Key).Union(visibles).OrderBy(x => x);
                foreach (var req in aMostrar)
                {
                    _estadosIdRequisicion.TryAdd(req, false);
                    FiltroIdRequisicionOpciones.Add(new OpcionFiltroCheckbox
                    {
                        Nombre = req,
                        IsChecked = _estadosIdRequisicion[req],
                        AlCambiarSeleccion = () => NotificarCheckboxCambiadoTexto("IDREQUISICION", req)
                    });
                }
                FiltrarListaCheckboxes(FiltroIdRequisicionOpciones, BusquedaIdRequisicion);
            }

            if (columnaExcluida != "EMPRESA")
            {
                var visibles = itemsVisibles.Select(e => e.Empresa).Where(emp => !string.IsNullOrEmpty(emp)).Distinct().ToList();
                FiltroEmpresaOpciones.Clear();
                var aMostrar = _estadosEmpresa.Where(x => x.Value).Select(x => x.Key).Union(visibles).OrderBy(x => x);
                foreach (var emp in aMostrar)
                {
                    _estadosEmpresa.TryAdd(emp, false);
                    FiltroEmpresaOpciones.Add(new OpcionFiltroCheckbox
                    {
                        Nombre = emp,
                        IsChecked = _estadosEmpresa[emp],
                        AlCambiarSeleccion = () => NotificarCheckboxCambiadoTexto("EMPRESA", emp)
                    });
                }
                FiltrarListaCheckboxes(FiltroEmpresaOpciones, BusquedaEmpresa);
            }

            if (columnaExcluida != "PROVEEDOR")
            {
                var visibles = itemsVisibles.Select(e => e.Proveedor).Where(prov => !string.IsNullOrEmpty(prov)).Distinct().ToList();
                FiltroProveedorOpciones.Clear();
                var aMostrar = _estadosProveedor.Where(x => x.Value).Select(x => x.Key).Union(visibles).OrderBy(x => x);
                foreach (var prov in aMostrar)
                {
                    _estadosProveedor.TryAdd(prov, false);
                    FiltroProveedorOpciones.Add(new OpcionFiltroCheckbox
                    {
                        Nombre = prov,
                        IsChecked = _estadosProveedor[prov],
                        AlCambiarSeleccion = () => NotificarCheckboxCambiadoTexto("PROVEEDOR", prov)
                    });
                }
                FiltrarListaCheckboxes(FiltroProveedorOpciones, BusquedaProveedor);
            }

            if (columnaExcluida != "NO_COTIZACION")
            {
                var visibles = itemsVisibles.Select(e => e.NoCotizacion).Where(cot => !string.IsNullOrEmpty(cot)).Distinct().ToList();
                FiltroNoCotizacionOpciones.Clear();
                var aMostrar = _estadosNoCotizacion.Where(x => x.Value).Select(x => x.Key).Union(visibles).OrderBy(x => x);
                foreach (var cot in aMostrar)
                {
                    _estadosNoCotizacion.TryAdd(cot, false);
                    FiltroNoCotizacionOpciones.Add(new OpcionFiltroCheckbox
                    {
                        Nombre = cot,
                        IsChecked = _estadosNoCotizacion[cot],
                        AlCambiarSeleccion = () => NotificarCheckboxCambiadoTexto("NO_COTIZACION", cot)
                    });
                }
                FiltrarListaCheckboxes(FiltroNoCotizacionOpciones, BusquedaNoCotizacion);
            }

            _isResetting = false;
        }

        private void NotificarCheckboxCambiadoTexto(string columnaOrigen, string claveTexto)
        {
            if (_isResetting) return;

            if (columnaOrigen == "IDREQUISICION" && FiltroIdRequisicionOpciones.FirstOrDefault(x => x.Nombre == claveTexto) is var optReq && optReq != null)
                _estadosIdRequisicion[claveTexto] = optReq.IsChecked;

            if (columnaOrigen == "UBICACION" && FiltroUbicacionOpciones.FirstOrDefault(x => x.Nombre == claveTexto) is var optUbi && optUbi != null)
                _estadosUbicacion[claveTexto] = optUbi.IsChecked;

            if (columnaOrigen == "EMPRESA" && FiltroEmpresaOpciones.FirstOrDefault(x => x.Nombre == claveTexto) is var optEmp && optEmp != null)
                _estadosEmpresa[claveTexto] = optEmp.IsChecked;

            if (columnaOrigen == "PROVEEDOR" && FiltroProveedorOpciones.FirstOrDefault(x => x.Nombre == claveTexto) is var optProv && optProv != null)
                _estadosProveedor[claveTexto] = optProv.IsChecked;

            if (columnaOrigen == "NO_COTIZACION" && FiltroNoCotizacionOpciones.FirstOrDefault(x => x.Nombre == claveTexto) is var optCot && optCot != null)
                _estadosNoCotizacion[claveTexto] = optCot.IsChecked;

            VistaOC.Refresh();
            RecalcularOpcionesFiltros(columnaOrigen);
        }

        private void FiltrarListaCheckboxes(ObservableCollection<OpcionFiltroCheckbox> coleccion, string textoBusqueda)
        {
            ICollectionView vista = CollectionViewSource.GetDefaultView(coleccion);
            if (vista == null) return;

            if (string.IsNullOrWhiteSpace(textoBusqueda))
            {
                vista.Filter = null;
            }
            else
            {
                vista.Filter = item =>
                {
                    if (item is OpcionFiltroCheckbox opcion)
                    {
                        return !string.IsNullOrEmpty(opcion.Nombre) &&
                               opcion.Nombre.Contains(textoBusqueda, StringComparison.OrdinalIgnoreCase);
                    }
                    return false;
                };
            }
        }

        private void LimpiarFiltros()
        {
            _isResetting = true;

            _busquedaUbicacion = string.Empty;
            _busquedaEmpresa = string.Empty;
            _busquedaProveedor = string.Empty;
            _busquedaNoCotizacion = string.Empty;
            _busquedaIdRequisicion = string.Empty;
            

            OnPropertyChanged(nameof(BusquedaUbicacion));
            OnPropertyChanged(nameof(BusquedaEmpresa));
            OnPropertyChanged(nameof(BusquedaProveedor));
            OnPropertyChanged(nameof(BusquedaNoCotizacion));
            OnPropertyChanged(nameof(BusquedaIdRequisicion));
            
            _estadosUbicacion.Clear();
            _estadosEmpresa.Clear();
            _estadosProveedor.Clear();
            _estadosNoCotizacion.Clear();
            _estadosIdRequisicion.Clear();

            _isResetting = false;

            VistaOC.Refresh();
            RecalcularOpcionesFiltros();
        }

        private void AbrirArchivoExcel()
        {
            try
            {
                if (OrdenCompraSeleccionada == null)
                {
                    MessageBox.Show("Por favor, seleccione una orden de compra de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(OrdenCompraSeleccionada.ArchivoOrdenCompra))
                {
                    MessageBox.Show("La orden de compra seleccionada no cuenta con un archivo adjunto.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string rutaLocal = _ocService.DescargarArchivoExcelTemporal(OrdenCompraSeleccionada.ArchivoOrdenCompra);
                Process.Start(new ProcessStartInfo(rutaLocal) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"DETALLE DEL ERROR:\n\nMensaje: {ex.Message}\n\nStackTrace:\n{ex.StackTrace}",
                    "Error en AbrirArchivoExcel", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}