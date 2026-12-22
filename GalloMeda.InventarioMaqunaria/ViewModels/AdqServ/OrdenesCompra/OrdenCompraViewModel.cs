using ClosedXML.Excel;
using GalloMeda.InventarioMaqunaria;
using Inventario.Core.DTOs.Materiales;
using Inventario.Core.Services.Adq_Serv.AdquisicionService;
using Inventario.Core.Services.Adq_Serv.OrdenesCompra;
using Inventario.Core.Services.Catalogos;
using Inventario.Core.Services.Economicos;
using Inventario.Core.Services.Logs;
using Inventario.Core.Services.UbicacionProyecto;
using Inventario.Data.Models;
using Inventario.Desktop.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Inventario.Desktop.ViewModels.AdqServ.OrdenesCompra
{
    public class OrdenCompraViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public ICommand AnadirConceptoCommand { get; }
        public ICommand EliminarConceptoCommand { get; }
        public ICommand GenerarExcelCommand { get; }

        public ObservableCollection<CatalogoProveedore> Proveedores { get; } = new();
        public ObservableCollection<CatalogoDivisa> Divisas { get; } = new();
        public ObservableCollection<CatalogoUbicacionesProyecto> Ubicaciones { get; } = new();
        public ObservableCollection<MaterialesDto> Materiales { get; } = new();
        public ObservableCollection<DetalleRequisicion> Detalles { get; } = new();
        public ObservableCollection<DetalleRequisicion> ConceptosRequisicion { get; } = new();

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly InventarioContext _contexto;
        public readonly CatalogoDivisasService _divisasService;
        private readonly UbicacionProyeectoService _UbiService;
        private readonly CatalogoProveedoresService _CatProveedoresService;
        private readonly CatalogoMateriales _CatMaterialesService;
        private readonly CatalogoEconomicosService _economicosService;
        private readonly OrdenCompraService _ordenCompService;
        private CatalogoEconomico? _economico;
        public CatalogoEconomico? Economico
        {
            get => _economico;
            set { _economico = value; OnPropertyChanged(); }
        }
        private readonly AdquisicionService _adqService;
        private readonly string _idRequisicion;

        
        public ICollectionView VistaEconomico { get; set; }


        private string? _observaciones;
        public string? Observaciones
        {
            get => _observaciones;
            set { _observaciones = value; OnPropertyChanged(); }
        }
        private int _idUbicacionSeleccionado;
        public int IdUbicacionSeleccionado
        {
            get => _idUbicacionSeleccionado;
            set
            {
                _idUbicacionSeleccionado = value;
                OnPropertyChanged();
            }
        }

        private string _idDivisaSeleccionado = string.Empty;
        public string IdDivisaSeleccionado
        {
            get => _idDivisaSeleccionado;
            set
            {
                if (_idDivisaSeleccionado != value)
                {
                    _idDivisaSeleccionado = value;
                    OnPropertyChanged();                }
            }
        }

        private readonly record struct TotalesOrdenCompra(
    decimal Subtotal,
    decimal Iva,
    decimal MontoRetencion,
    decimal Total);

        private TotalesOrdenCompra CalcularTotalesOC()
        {
            decimal subtotal = Detalles.Sum(d => d.PrecioUnitario * d.Cantidad);
            decimal retencionPorcentaje = Retencion ?? 0;
            decimal montoRetencion = Math.Round(subtotal * (retencionPorcentaje / 100m), 2, MidpointRounding.AwayFromZero);

            decimal iva = !string.Equals(IdDivisaSeleccionado, "MXN", StringComparison.OrdinalIgnoreCase)
                ? Math.Round(subtotal * ((Tax ?? 0) / 100m), 2, MidpointRounding.AwayFromZero)
                : Math.Round(subtotal * 0.16m, 2, MidpointRounding.AwayFromZero);

            decimal total = subtotal + iva - montoRetencion;
            return new TotalesOrdenCompra(subtotal, iva, montoRetencion, total);
        }

        private string? _ubicacionSeleccionada;
        public string? UbicacionSeleccionada
        {
            get => _ubicacionSeleccionada;
            set
            {
                if (_ubicacionSeleccionada != value)
                {
                    _ubicacionSeleccionada = value;
                    OnPropertyChanged();
                    ActualizarConsecutivo();
                }
            }
        }

        private string? _observacionesOC;
        public string? ObservacionesOC
        {
            get => _observacionesOC;
            set { _observacionesOC = value; OnPropertyChanged(); }
        }

        private string? _idRequisicionTexto;
        public string? IdRequisicionTexto
        {
            get => _idRequisicionTexto;
            set { _idRequisicionTexto = value; OnPropertyChanged(); }
        }

        private string? _idEconomico;
        public string? IdEconomico
        {
            get => _idEconomico;
            set { _idEconomico = value; OnPropertyChanged(); }
        }

        private CatalogoProveedore? _proveedorSeleccionado;
        public CatalogoProveedore? ProveedorSeleccionado
        {
            get => _proveedorSeleccionado;
            set
            {
                if (_proveedorSeleccionado != value)
                {
                    _proveedorSeleccionado = value;
                    OnPropertyChanged();
                    ActualizarDatosProveedor();
                }
            }
        }

        private string? _tipoOcSeleccionada;
        public string? TipoOcSeleccionada
        {
            get => _tipoOcSeleccionada;
            set
            {
                if (_tipoOcSeleccionada != value)
                {
                    _tipoOcSeleccionada = value;
                    OnPropertyChanged();
                    ActualizarDatosEmpresa();
                }
            }
        }

        private string? _empresaSeleccionada;
        public string? EmpresaSeleccionada
        {
            get => _empresaSeleccionada;
            set
            {
                if (_empresaSeleccionada != value)
                {
                    _empresaSeleccionada = value;
                    OnPropertyChanged();
                    ActualizarDatosEmpresa();
                }
            }
        }

        private string? _razonSocial;
        public string? RazonSocial
        {
            get => _razonSocial;
            set { _razonSocial = value; OnPropertyChanged(); }
        }

        private string? _refProveedor;
        public string? RefProveedor
        {
            get => _refProveedor;
            set { _refProveedor = value; OnPropertyChanged(); }
        }

        private string? _razonSocialEmpresa;
        public string? RazonSocialEmpresa
        {
            get => _razonSocialEmpresa;
            set { _razonSocialEmpresa = value; OnPropertyChanged(); }
        }

        private string? _telefono;
        public string? Telefono
        {
            get => _telefono;
            set { _telefono = value; OnPropertyChanged(); }
        }

        private string? _correoElectronico;
        public string? CorreoElectronico
        {
            get => _correoElectronico;
            set { _correoElectronico = value; OnPropertyChanged(); }
        }

        private string? _direccionCompleta;
        public string? DireccionCompleta
        {
            get => _direccionCompleta;
            set { _direccionCompleta = value; OnPropertyChanged(); }
        }

        private int? _retencion;
        public int? Retencion
        {
            get => _retencion;
            set { _retencion = value; OnPropertyChanged(); }
        }

        private int? _tax;
        public int? Tax
        {
            get => _tax;
            set { _tax = value; OnPropertyChanged(); }
        }

        private string? _direccionCompletaEmpresa;
        public string? DireccionCompletaEmpresa
        {
            get => _direccionCompletaEmpresa;
            set { _direccionCompletaEmpresa = value; OnPropertyChanged(); }
        }

        private string? _rfc;
        public string? Rfc
        {
            get => _rfc;
            set { _rfc = value; OnPropertyChanged(); }
        }

        private string? _regimenFiscal;
        public string? RegimenFiscal
        {
            get => _regimenFiscal;
            set { _regimenFiscal = value; OnPropertyChanged(); }
        }

        private string? _contacto;
        public string? Contacto
        {
            get => _contacto;
            set { _contacto = value; OnPropertyChanged(); }
        }

        private string? _usoCfdi;
        public string? UsoCfdi
        {
            get => _usoCfdi;
            set { _usoCfdi = value; OnPropertyChanged(); }
        }

        private string? _formaPago;
        public string? FormaPago
        {
            get => _formaPago;
            set { _formaPago = value; OnPropertyChanged(); }
        }

        private string? _consecutivoGenerado;
        public string? ConsecutivoGenerado
        {
            get => _consecutivoGenerado;
            set { _consecutivoGenerado = value; OnPropertyChanged(); }
        }

        private DateTime _fechaActual = DateTime.Now;
        public DateTime FechaActual
        {
            get => _fechaActual;
            set
            {
                if (_fechaActual != value)
                {
                    _fechaActual = value;
                    OnPropertyChanged();
                    ActualizarConsecutivo();
                }
            }
        }

        private void ActualizarConsecutivo()
        {
            ConsecutivoGenerado = $"{EmpresaSeleccionada} - OC - 000 - {UbicacionSeleccionada} - {FechaActual:yyyy}";
        }

        public OrdenCompraViewModel(InventarioContext context, string idRequisicion,
                            AdquisicionService adqService, LogsService logs,
                            UbicacionProyeectoService ubiService, OrdenCompraService ordenCompService, CatalogoDivisasService catalogoDivisasService,
                            IServiceScopeFactory scopeFactory)
        {
            _contexto = context ?? throw new ArgumentNullException(nameof(context));
            _idRequisicion = idRequisicion;
            _divisasService = catalogoDivisasService ?? throw new ArgumentNullException(nameof(catalogoDivisasService));
            _adqService = adqService ?? throw new ArgumentNullException(nameof(adqService));
            _ordenCompService = ordenCompService ?? throw new ArgumentNullException(nameof(ordenCompService));
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            IdRequisicionTexto = idRequisicion;

            _UbiService = new UbicacionProyeectoService(context);
            _CatProveedoresService = new CatalogoProveedoresService(context);
            _CatMaterialesService = new CatalogoMateriales(context);
            _economicosService = new CatalogoEconomicosService(context, logs);

            AnadirConceptoCommand = new RelayCommand(_ => AbrirSelectorMaterial());
            EliminarConceptoCommand = new RelayCommand(EjecutarEliminarConcepto);
            GenerarExcelCommand = new RelayCommand(EjecutarGenerarExcel);

            CargarCatalogos();
            _ = CargarEconomicoAsync(idRequisicion);
        }

        private async Task CargarEconomicoAsync(string idRequisicion)
        {
            try
            {
                IdEconomico = await _adqService.ObtenerEconomicoAsync(idRequisicion);
                Economico = _economicosService.ObtenerEconomicoResumido(IdEconomico);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar el económico: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void CargarDatosRequisicion()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_idRequisicion))
                    return;

                var req = _contexto.Requisiciones
                    .AsNoTracking()
                    .FirstOrDefault(r => r.IdRequisicion == _idRequisicion);

                if (req == null)
                {
                    MessageBox.Show($"No se encontró la requisición '{_idRequisicion}' en la base de datos.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(req.ArchivoReq))
                {
                    MessageBox.Show($"La requisición '{_idRequisicion}' no tiene un archivo Excel asociado (ArchivoReq vacío).", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;

                }

                string rutaLocal = _adqService.DescargarArchivoExcelTemporal(req.ArchivoReq);
                CargarConceptosRequisicionDesdeExcel(rutaLocal);

                if (ConceptosRequisicion.Count == 0)
                {
                    MessageBox.Show($"Se descargó '{req.ArchivoReq}', pero no se encontraron partidas debajo del encabezado de conceptos.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar conceptos del Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReordenarPartidas()
        {
            int index = 1;
            foreach (var item in Detalles)
            {
                item.Partida = index++;
            }
        }

        public void CargarConceptosRequisicionDesdeExcel(string rutaArchivoExcel)
        {
            ConceptosRequisicion.Clear();

            var items = _adqService.LeerConceptosDesdeExcel(rutaArchivoExcel);
            foreach (var item in items)
            {
                ConceptosRequisicion.Add(item);
            }
        }

        private void EjecutarEliminarConcepto(object? parametro)
        {
            if (parametro is DetalleRequisicion detalle)
            {
                Detalles.Remove(detalle);
                ReordenarPartidas();
            }
        }

        private void ActualizarDatosProveedor()
        {
            if (_proveedorSeleccionado != null)
            {
                RazonSocial = _proveedorSeleccionado.RazonSocial ?? string.Empty;

                var partesDireccion = new[]
                {
                    _proveedorSeleccionado.Calle,
                    _proveedorSeleccionado.Numero,
                    _proveedorSeleccionado.Colonia,
                    _proveedorSeleccionado.Ciudad,
                    _proveedorSeleccionado.Estado
                };

                DireccionCompleta = string.Join(", ", partesDireccion.Where(p => !string.IsNullOrWhiteSpace(p)));
                Telefono = _proveedorSeleccionado.NumeroTelefonico ?? string.Empty;
                CorreoElectronico = _proveedorSeleccionado.CorreoElectronico ?? string.Empty;
                Contacto = _proveedorSeleccionado.Contacto ?? string.Empty;
            }
            else
            {
                RazonSocial = string.Empty;
                DireccionCompleta = string.Empty;
                Telefono = string.Empty;
                CorreoElectronico = string.Empty;
                Contacto = string.Empty;
            }
        }

        private void ActualizarDatosEmpresa()
        {
            if (_empresaSeleccionada == "CGM")
            {
                RazonSocialEmpresa = "CONSTRUCTORA GALLO MEDA";
                DireccionCompletaEmpresa = "Detroit No. 16 Col. Ferrocarril, C.P. 44440, Guadalajara, Jal. Mex. Tel (33) 3942 3070";
                Rfc = "CGM81093083A";
                RegimenFiscal = "SOCIEDAD ANONIMA DE CAPITAL VARIABLE";
            }
            else if (_empresaSeleccionada == "OX")
            {
                RazonSocialEmpresa = "OX TRANSPORTE Y LOGISTICA";
                DireccionCompletaEmpresa = "Detroit No. 16 Col. Ferrocarril, C.P. 44440, Guadalajara, Jal. Mex. Tel (33) 3942 3070";
                Rfc = "OTL200904QF9";
                RegimenFiscal = "SOCIEDAD ANONIMA DE CAPITAL VARIABLE";
            }
            else
            {
                RazonSocialEmpresa = string.Empty;
                DireccionCompletaEmpresa = string.Empty;
                Rfc = string.Empty;
                RegimenFiscal = string.Empty;
            }
        }

        public void CargarCatalogos()
        {
            Proveedores.Clear();
            var datosproveedores = _CatProveedoresService.ObtenerProveedores();
            if (datosproveedores != null)
            {
                foreach (var proveedor in datosproveedores)
                {
                    Proveedores.Add(proveedor);
                }
            }

            Divisas.Clear();
            var datosDivisas = _divisasService.ObtenerDivisas();
            if (datosDivisas != null)
            {
                foreach (var divisa in datosDivisas)
                {
                    Divisas.Add(divisa);
                }
            }

            Ubicaciones.Clear();
            var datosUbicaciones = _UbiService.ObtenerUbicacionesConSiglas();
            if (datosUbicaciones != null)
            {
                foreach (var ubicacion in datosUbicaciones)
                {
                    Ubicaciones.Add(ubicacion);
                }
            }

        }

        private void AbrirSelectorMaterial()
        {
            using var context = new InventarioContext();
            var materialesService = new CatalogoMateriales(context);
            var catalogo = materialesService.ObtenerMaterialInfo();

            var modalVm = new BuscarMaterialViewModel(catalogo);
            var modalWindow = new BuscarMaterialWindow(modalVm)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (modalWindow.ShowDialog() == true && modalVm.MaterialSeleccionado != null)
            {
                var mat = modalVm.MaterialSeleccionado;

                var existente = Detalles.FirstOrDefault(d => d.IdMaterial == mat.IdMaterial);
                if (existente != null)
                {
                    existente.Cantidad += 1;
                    return;
                }

                Detalles.Add(new DetalleRequisicion
                {
                    Partida = Detalles.Count + 1,
                    IdMaterial = mat.IdMaterial,
                    Descripcion = mat.DescripcionCorta,
                    Unidad = mat.UnidadMedida,
                    Cantidad = 1
                });
            }
        }

        private void EjecutarGenerarExcel(object? obj)
        {
            try
            {
                if (ProveedorSeleccionado == null)
                {
                    MessageBox.Show("Seleccione un proveedor para la orden de compra.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var siglas = _UbiService.ObtenerSiglas(IdUbicacionSeleccionado);
                var nombreUbicacion = _UbiService.ObtenerNombreUbi(IdUbicacionSeleccionado);
                if (string.IsNullOrEmpty(EmpresaSeleccionada))
                {
                    MessageBox.Show("Seleccione una empresa para la requisicion.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (Detalles == null || Detalles.Count == 0)
                {
                    MessageBox.Show("Debe agregar al menos un concepto en la orden de compra.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_tipoOcSeleccionada == null)
                {
                    MessageBox.Show("Se debe seleccionar si la requisicion se liquidara de manera parcial o completa.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int idUbicacionReal = Ubicaciones.FirstOrDefault(u => u.IdUbicacion == IdUbicacionSeleccionado)?.IdUbicacion ?? 0;
                int siguienteConsecutivo = 0;

                using (var scope = _scopeFactory.CreateScope())
                {
                    var contextoTemporal = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    int ultimoConsecutivoTemp = contextoTemporal.OrdenesCompras
                        .Where(o => o.Empresa == EmpresaSeleccionada && o.IdUbicacion == idUbicacionReal)
                        .Select(o => (int?)o.Consecutivo)
                        .Max() ?? 0;

                    siguienteConsecutivo = ultimoConsecutivoTemp + 1;
                }

                string folioDinamico = $"{EmpresaSeleccionada} - OC - {siguienteConsecutivo:D3} - {siglas} - {FechaActual:yyyy}";
                string nombreArchivoRemoto = $"{folioDinamico}.xlsx";
                string rutaTemporal = Path.Combine(Path.GetTempPath(), nombreArchivoRemoto);

                const int maxPartidasPorHoja = 28;
                var bloquesPartidas = Detalles.Chunk(maxPartidasPorHoja).ToList();

                decimal subTotalGeneral = Detalles.Sum(d => d.PrecioUnitario * d.Cantidad);

                byte[]? firmaBytes = null;
                if (!string.IsNullOrWhiteSpace(App.Session?.FirmaPath))
                {
                    try
                    {
                        string urlFirmaWeb = $"http://enlaceferroviario.com{App.Session.FirmaPath}";
                        using var webClient = new WebClient();
                        webClient.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                        firmaBytes = webClient.DownloadData(urlFirmaWeb);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al descargar la firma: " + ex.Message);
                    }
                }

                using (var workbook = new XLWorkbook())
                {
                    workbook.Unprotect();

                    for (int indiceHoja = 0; indiceHoja < bloquesPartidas.Count; indiceHoja++)
                    {
                        string nombreHoja = bloquesPartidas.Count == 1
                            ? "Orden de Compra"
                            : $"OC Hoja {indiceHoja + 1}";

                        IXLWorksheet ws;

                        if (indiceHoja == 0)
                        {
                            ws = workbook.Worksheets.Add(nombreHoja);
                        }
                        else
                        {
                            var wsBase = workbook.Worksheet(1);
                            ws = wsBase.CopyTo(workbook, nombreHoja);
                            LimpiarContenidoDinamicoHoja(ws);
                        }

                        ws.ShowGridLines = true;
                        ws.Unprotect();

                        RellenarHojaOrdenCompra(
                            ws: ws,
                            partidasHoja: bloquesPartidas[indiceHoja],
                            subTotalGeneral: subTotalGeneral,
                            folioDinamico: folioDinamico,
                            nombreUbicacion: nombreUbicacion,
                            firmaBytes: firmaBytes,
                            numeroHoja: indiceHoja + 1,
                            totalHojas: bloquesPartidas.Count
                        );
                    }

                    workbook.SaveAs(rutaTemporal);
                }

                var totales = CalcularTotalesOC();

                bool exito = _ordenCompService.NuevaOrdenCompra(
                    idRequisicion: IdRequisicionTexto,
                    idUbicacion: IdUbicacionSeleccionado,
                    idProveedor: ProveedorSeleccionado.IdProveedor,
                    empresa: EmpresaSeleccionada,
                    noCotizacion: RefProveedor,
                    rutaArchivoLocal: rutaTemporal,
                    nombreArchivoRemoto: nombreArchivoRemoto,
                    idDivisa: IdDivisaSeleccionado,
                    out string idOrdenCompraGenerada,
                    total: totales.Total
                );

                if (exito)
                {
                    _ordenCompService.GuardarDetallesOrdenCompra(idOrdenCompraGenerada, Detalles);
                    var saveFileDialog = new SaveFileDialog
                    {
                        Filter = "Excel Files|*.xlsx",
                        FileName = nombreArchivoRemoto
                    };

                    if (saveFileDialog.ShowDialog() == true)
                    {
                        File.Copy(rutaTemporal, saveFileDialog.FileName, overwrite: true);
                    }

                    if (_tipoOcSeleccionada == "COM")
                    {
                        _adqService.LiquidarRequisicionAsync(IdRequisicionTexto);
                    }
                    if (_tipoOcSeleccionada == "PAR")
                    {
                        _adqService.LiquidarProcesoRequisicionAsync(IdRequisicionTexto);
                    }

                    MessageBox.Show("Orden de compra guardada en el servidor FTP y en la base de datos exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                var sb = new System.Text.StringBuilder();
                Exception? actual = ex;
                while (actual != null)
                {
                    sb.AppendLine(actual.Message);
                    actual = actual.InnerException;
                }

                MessageBox.Show($"Error al guardar la orden de compra:\n{sb}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LimpiarContenidoDinamicoHoja(IXLWorksheet ws)
        {
            foreach (var pic in ws.Pictures.ToList())
            {
                pic.Delete();
            }

            if (ws.LastRowUsed() != null)
            {
                int ultimaFila = ws.LastRowUsed().RowNumber();
                if (ultimaFila >= 18)
                {
                    var rangoLimpiar = ws.Range(18, 1, ultimaFila, 8);
                    rangoLimpiar.Unmerge();
                    rangoLimpiar.Clear(XLClearOptions.All);
                }
            }
        }

        private void RellenarHojaOrdenCompra(
            IXLWorksheet ws,
            IEnumerable<DetalleRequisicion> partidasHoja,
            decimal subTotalGeneral,
            string folioDinamico,
            string? nombreUbicacion,
            byte[]? firmaBytes,
            int numeroHoja,
            int totalHojas)
        {
            ws.Column(1).Width = 8;
            ws.Column(2).Width = 8.78;
            ws.Column(3).Width = 8.67;
            ws.Column(4).Width = 46.44;
            ws.Column(5).Width = 17.56;
            ws.Column(6).Width = 14;
            ws.Column(7).Width = 14;
            ws.Column(8).Width = 13;

            var rangoIcono = ws.Range("A1:C1");
            rangoIcono.Merge();

            string imagePath = string.Empty;
            string basePath = AppDomain.CurrentDomain.BaseDirectory;

            if (EmpresaSeleccionada == "CGM")
            {
                imagePath = Path.Combine(basePath, "Resources", "gallo_meda_icon.png");
            }
            else if (EmpresaSeleccionada == "OX")
            {
                imagePath = Path.Combine(basePath, "Resources", "grupo_ox.jpeg");
            }

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                ws.AddPicture(imagePath).MoveTo(ws.Cell("A1")).WithSize(150, 50);
            }
            else if (numeroHoja == 1)
            {
                MessageBox.Show($"No se encontró la imagen en la ruta: {imagePath}", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            string tituloFolio = totalHojas > 1
                ? $"{folioDinamico} (Hoja {numeroHoja} de {totalHojas})"
                : folioDinamico;

            var rangoTitulo = ws.Range("E1:G1");
            rangoTitulo.Merge();
            rangoTitulo.FirstCell().Value = "NO. ORDEN DE COMPRA";
            rangoTitulo.FirstCell().Style.Font.Bold = true;
            rangoTitulo.FirstCell().Style.Font.FontSize = 16;
            rangoTitulo.FirstCell().Style.Font.FontColor = XLColor.FromHtml("#1F4E78");

            var rangoSub = ws.Range("E2:H2");
            rangoSub.Merge();
            rangoSub.FirstCell().Value = tituloFolio;
            rangoSub.FirstCell().Style.Font.Italic = true;

            var rangoUbi = ws.Range("E3:H3");
            rangoUbi.Merge();
            rangoUbi.FirstCell().Value = FechaActual;
            rangoUbi.FirstCell().Style.DateFormat.Format = "dd/MM/yyyy";
            rangoUbi.FirstCell().Style.Font.Italic = true;

            var rangoRequi = ws.Range("E4:H4");
            rangoRequi.Merge();
            rangoRequi.FirstCell().Value = IdRequisicionTexto;
            rangoRequi.FirstCell().Style.Font.Italic = true;

            var rangoInfo = ws.Range("A4:C4");
            rangoInfo.Merge();
            rangoInfo.FirstCell().Value = "INFORMACIÓN PROVEEDOR";
            rangoInfo.FirstCell().Style.Font.Bold = true;
            rangoInfo.FirstCell().Style.Font.FontColor = XLColor.FromHtml("#1F4E78");

            var r5_ab = ws.Range("A5:B5"); r5_ab.Merge(); r5_ab.FirstCell().Value = "RAZON SOCIAL:";
            var r5_cd = ws.Range("C5:D5"); r5_cd.Merge(); r5_cd.FirstCell().Value = RazonSocial ?? string.Empty;

            ws.Cell("E5").Value = "ATENCION A:";
            var r5_fgh = ws.Range("F5:H5"); r5_fgh.Merge(); r5_fgh.FirstCell().Value = Contacto ?? string.Empty;

            var r6_ab = ws.Range("A6:B6"); r6_ab.Merge(); r6_ab.FirstCell().Value = "TELEFONO:";
            var r6_cd = ws.Range("C6:D6"); r6_cd.Merge(); r6_cd.FirstCell().Value = Telefono ?? string.Empty;

            ws.Cell("E6").Value = "EMAIL:";
            var r6_fgh = ws.Range("F6:H6"); r6_fgh.Merge(); r6_fgh.FirstCell().Value = CorreoElectronico ?? string.Empty;

            var r7_ab = ws.Range("A7:B7"); r7_ab.Merge(); r7_ab.FirstCell().Value = "DIRECCION:";
            var r7_cf = ws.Range("C7:F7"); r7_cf.Merge(); r7_cf.FirstCell().Value = DireccionCompleta ?? string.Empty;

            var rangoEquipo = ws.Range("A9:C9");
            rangoEquipo.Merge();
            rangoEquipo.FirstCell().Value = "DATOS DEL EQUIPO O UNIDAD";
            rangoEquipo.FirstCell().Style.Font.Bold = true;
            rangoEquipo.FirstCell().Style.Font.FontColor = XLColor.FromHtml("#1F4E78");

            var r10_ab = ws.Range("A10:B10"); r10_ab.Merge(); r10_ab.FirstCell().Value = "No. Económico:";
            var r10_cd = ws.Range("C10:D10"); r10_cd.Merge(); r10_cd.FirstCell().Value = Economico?.IdEconomico ?? string.Empty;

            var r11_ab = ws.Range("A11:B11"); r11_ab.Merge(); r11_ab.FirstCell().Value = "Descripcion:";
            var r11_cd = ws.Range("C11:D11"); r11_cd.Merge(); r11_cd.FirstCell().Value = Economico?.Descripcion ?? string.Empty;

            var r12_ab = ws.Range("A12:B12"); r12_ab.Merge(); r12_ab.FirstCell().Value = "Marca:";
            var r12_cd = ws.Range("C12:D12"); r12_cd.Merge(); r12_cd.FirstCell().Value = Economico?.IdMarcaNavigation?.NombreMarca ?? string.Empty;

            var r13_ab = ws.Range("A13:B13"); r13_ab.Merge(); r13_ab.FirstCell().Value = "Modelo:";
            var r13_cd = ws.Range("C13:D13"); r13_cd.Merge(); r13_cd.FirstCell().Value = Economico?.Modelo ?? string.Empty;

            var r14_ab = ws.Range("A14:B14"); r14_ab.Merge(); r14_ab.FirstCell().Value = "No. Serie:";
            var r14_cd = ws.Range("C14:D14"); r14_cd.Merge(); r14_cd.FirstCell().Value = Economico?.Serie ?? string.Empty;

            ws.Cell("E10").Value = "Tipo de Motor:";
            var r10_fgh = ws.Range("F10:H10"); r10_fgh.Merge(); r10_fgh.FirstCell().Value = Economico?.IdCombustibleNavigation?.DescripcionCombustible ?? string.Empty;

            ws.Cell("E11").Value = "Marca de Motor:";
            var r11_fgh = ws.Range("F11:H11"); r11_fgh.Merge(); r11_fgh.FirstCell().Value = Economico?.MarcaMotorNavigation?.NombreMarca ?? string.Empty;

            ws.Cell("E12").Value = "Modelo de Motor:";
            var r12_fgh = ws.Range("F12:H12"); r12_fgh.Merge(); r12_fgh.FirstCell().Value = Economico?.ModeloMotor ?? string.Empty;

            ws.Cell("E13").Value = "Serie de Motor:";
            var r13_fgh = ws.Range("F13:H13"); r13_fgh.Merge(); r13_fgh.FirstCell().Value = Economico?.SerieMotor ?? string.Empty;

            var rangoConceptos = ws.Range("A16:C16");
            rangoConceptos.Merge();
            rangoConceptos.FirstCell().Value = "CONCEPTOS / PARTIDAS";
            rangoConceptos.FirstCell().Style.Font.Bold = true;
            rangoConceptos.FirstCell().Style.Font.FontColor = XLColor.FromHtml("#1F4E78");

            ws.Cell("E16").Value = "TIPO DE MONEDA: ";
            ws.Cell("F16").Value = IdDivisaSeleccionado;

            string[] headers = { "Partida", "Cantidad", "Unidad", "Descripción", "Precio Unitario", "Importe" };
            int[] columnasHeaders = { 1, 2, 3, 4, 7, 8 };
            int headerRow = 17;

            for (int i = 0; i < headers.Length; i++)
            {
                int col = columnasHeaders[i];
                IXLRange rangoHeader = col == 4
                    ? ws.Range(headerRow, 4, headerRow, 6)
                    : ws.Range(headerRow, col, headerRow, col);

                if (col == 4)
                {
                    rangoHeader.Merge();
                }

                var cell = rangoHeader.FirstCell();
                cell.Value = headers[i];
                rangoHeader.Style.Font.Bold = true;
                rangoHeader.Style.Font.FontColor = XLColor.White;
                rangoHeader.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
                rangoHeader.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // Espacio fijo de 28 partidas: filas 18 a 45 inclusive
            const int filaInicioPartidas = 18;
            const int capacidadMaximaPartidas = 28;
            int rowIdx = filaInicioPartidas;

            foreach (var det in partidasHoja.Take(capacidadMaximaPartidas))
            {
                decimal importe = det.PrecioUnitario * det.Cantidad;

                ws.Cell(rowIdx, 1).Value = det.Partida;
                ws.Cell(rowIdx, 2).Value = det.Cantidad;
                ws.Cell(rowIdx, 3).Value = det.Unidad ?? string.Empty;

                var rangoDescPartida = ws.Range(rowIdx, 4, rowIdx, 6);
                rangoDescPartida.Merge();
                rangoDescPartida.FirstCell().Value = det.Descripcion ?? string.Empty;
                rangoDescPartida.Style.Alignment.WrapText = true;

                ws.Cell(rowIdx, 7).Value = det.PrecioUnitario;
                ws.Cell(rowIdx, 8).Value = importe;

                for (int c = 1; c <= 8; c++)
                {
                    ws.Cell(rowIdx, c).Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                    ws.Cell(rowIdx, c).Style.Border.BottomBorderColor = XLColor.LightGray;
                }

                rowIdx++;
            }

            // Fila de precios fija en la fila 46 con los totales globales de toda la orden de compra
            const int filaPrecios = 46;

            decimal retencionPorcentaje = Retencion ?? 0;
            decimal montoRetencion = Math.Round(subTotalGeneral * (retencionPorcentaje / 100m), 2, MidpointRounding.AwayFromZero);

            decimal iva = !string.Equals(IdDivisaSeleccionado, "MXN", StringComparison.OrdinalIgnoreCase)
                ? Math.Round(subTotalGeneral * ((Tax ?? 0) / 100m), 2, MidpointRounding.AwayFromZero)
                : Math.Round(subTotalGeneral * 0.16m, 2, MidpointRounding.AwayFromZero);

            decimal total = subTotalGeneral + iva - montoRetencion;

            ws.Cell(filaPrecios, 7).Value = "SUBTOTAL: ";
            ws.Cell(filaPrecios, 8).Value = subTotalGeneral;
            ws.Cell(filaPrecios + 1, 7).Value = "IVA: ";
            ws.Cell(filaPrecios + 1, 8).Value = iva;
            ws.Cell(filaPrecios + 2, 7).Value = "RETENCION / ISR: ";
            ws.Cell(filaPrecios + 2, 8).Value = montoRetencion;
            ws.Cell(filaPrecios + 3, 7).Value = "TOTAL: ";
            ws.Cell(filaPrecios + 3, 8).Value = total;

            var r50_fgh = ws.Range("A50:B50");
            r50_fgh.Merge();
            r50_fgh.FirstCell().Value = "Observaciones";

            var r51_fgh = ws.Range("A51:H53");
            r51_fgh.Merge();
            r51_fgh.FirstCell().Value = Observaciones ?? string.Empty;
            r51_fgh.Style.Alignment.WrapText = true;
            r51_fgh.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

            int filaObservaciones = filaPrecios + 9;
            int filaObservacionesBaja = filaObservaciones + 1;

            ws.Cell(filaObservaciones, 1).Value = "FACTURAR A:";
            ws.Cell(filaObservaciones, 1).Style.Font.Bold = true;
            ws.Cell(filaObservaciones + 1, 1).Value = DireccionCompletaEmpresa;
            ws.Cell(filaObservaciones + 2, 1).Value = nombreUbicacion;
            ws.Cell(filaObservaciones + 3, 1).Value = Rfc;
            ws.Cell(filaObservaciones + 4, 1).Value = RegimenFiscal;
            ws.Cell(filaObservaciones + 5, 1).Value = UsoCfdi;
            ws.Cell(filaObservaciones + 6, 1).Value = FormaPago;

            ws.Cell(filaObservaciones, 5).Value = "ENTREGAR EN:";
            var rangoObservaciones = ws.Range(filaObservacionesBaja, 5, filaObservacionesBaja + 5, 7);
            rangoObservaciones.Merge();
            rangoObservaciones.FirstCell().Value = ObservacionesOC ?? string.Empty;
            rangoObservaciones.Style.Alignment.WrapText = true;
            rangoObservaciones.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

            int filaFirmas = filaObservaciones + 10;
            ws.Cell(filaFirmas, 2).Value = "___________________________________";
            ws.Cell(filaFirmas, 5).Value = "___________________________________";

            filaFirmas++;
            ws.Cell(filaFirmas, 2).Value = $"Compras y Adquisiciones: {App.Session?.NombreCompleto}";
            ws.Cell(filaFirmas, 5).Value = $"Firma Autorizador: {Contacto}";
            ws.Cell(filaFirmas, 2).Style.Font.Bold = true;
            ws.Cell(filaFirmas, 5).Style.Font.Bold = true;

            if (firmaBytes != null && firmaBytes.Length > 0)
            {
                using var ms = new MemoryStream(firmaBytes);
                var image = ws.AddPicture(ms);
                image.Name = $"FirmaSolicitante_{numeroHoja}";
                image.MoveTo(ws.Cell(filaFirmas - 3, 2));
                image.WithSize(140, 50);
            }

            int ultimaFilaImpresion = Math.Max(80, filaFirmas + 3);
            ws.PageSetup.PrintAreas.Add($"A1:H{ultimaFilaImpresion}");
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.Footer.Center.AddText("Detroit 16. Col. Ferrocarril. Guadalajara. Jalisco. Mexico. C.P. 44440 Tel. (3339423080)");
        }

    }
}