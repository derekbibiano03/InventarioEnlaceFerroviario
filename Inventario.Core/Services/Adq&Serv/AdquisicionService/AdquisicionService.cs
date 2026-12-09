using ClosedXML.Excel;
using Inventario.Core.DTOs;
using Inventario.Core.DTOs.Requisicion;
using Inventario.Core.Services;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;

namespace Inventario.Core.Services.Adq_Serv.AdquisicionService
{
    public class AdquisicionService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private DateTime _fechaActual = DateTime.Now;
        private readonly string _hostFtp;
        private readonly string _usuarioFtp;
        private readonly string _contrasenaFtp;
        private readonly string _directorioRemotoRequisiciones;

        public AdquisicionService(IServiceScopeFactory scopeFactory, IOptions<FtpSettings> ftpSettings)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

            var settings = ftpSettings.Value;
            _hostFtp = settings.Host;
            _usuarioFtp = settings.Usuario;
            _usuarioFtp = settings.Usuario;
            _contrasenaFtp = settings.Contrasena;
            _directorioRemotoRequisiciones = settings.DirectorioRemotoRequisiciones;
        }

        public string DescargarArchivoExcelTemporal(string nombreArchivoRemoto)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));

            string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
            string directorioLimpio = _directorioRemotoRequisiciones.TrimEnd('/');
            string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
            string soloNombreArchivo = Path.GetFileName(archivoLimpio);
            string rutaLocalTemporal = Path.Combine(Path.GetTempPath(), soloNombreArchivo);

            using var client = new WebClient();
            client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
            client.DownloadFile(urlRemota, rutaLocalTemporal);

            return rutaLocalTemporal;
        }

        public async Task<string> DescargarArchivoExcelTemporalAsync(string nombreArchivoRemoto)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));

            string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
            string directorioLimpio = _directorioRemotoRequisiciones.TrimEnd('/');
            string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
            string soloNombreArchivo = Path.GetFileName(archivoLimpio);
            string rutaLocalTemporal = Path.Combine(Path.GetTempPath(), soloNombreArchivo);

            using var client = new WebClient();
            client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
            await client.DownloadFileTaskAsync(new Uri(urlRemota), rutaLocalTemporal);

            return rutaLocalTemporal;
        }

        public List<DetalleRequisicion> LeerConceptosDesdeExcel(string rutaArchivoExcel)
        {
            var conceptos = new List<DetalleRequisicion>();

            if (string.IsNullOrWhiteSpace(rutaArchivoExcel) || !File.Exists(rutaArchivoExcel))
                return conceptos;

            using var stream = new FileStream(rutaArchivoExcel, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var hoja = workbook.Worksheets.First();

            int filaEncabezado = -1;
            int ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 0;

            for (int fila = 1; fila <= ultimaFila; fila++)
            {
                string col1 = hoja.Cell(fila, 1).GetString().Trim();
                string col2 = hoja.Cell(fila, 2).GetString().Trim();
                string col4 = hoja.Cell(fila, 4).GetString().Trim();
                string col5 = hoja.Cell(fila, 5).GetString().Trim();

                if (col1.Equals("Partida", StringComparison.OrdinalIgnoreCase) &&
                    col4.IndexOf("Descripc", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    col2.StartsWith("Cantidad", StringComparison.OrdinalIgnoreCase) &&
                    col5.StartsWith("No. Parte", StringComparison.OrdinalIgnoreCase))
                {
                    filaEncabezado = fila;
                    break;
                }
            }

            if (filaEncabezado == -1)
                return conceptos;

            for (int fila = filaEncabezado + 1; fila <= ultimaFila; fila++)
            {
                string partidaTexto = hoja.Cell(fila, 1).GetString().Trim();
                string cantidadTexto = hoja.Cell(fila, 2).GetString().Trim();
                string unidad = hoja.Cell(fila, 3).GetString().Trim();
                string descripcion = hoja.Cell(fila, 4).GetString().Trim();
                string noParte = hoja.Cell(fila, 5).GetString().Trim();

                if (string.IsNullOrWhiteSpace(partidaTexto) && string.IsNullOrWhiteSpace(descripcion))
                    break;

                int.TryParse(partidaTexto, out int partida);
                if (partida <= 0)
                    partida = conceptos.Count + 1;

                decimal.TryParse(cantidadTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cantidad);
                if (cantidad == 0 && !string.IsNullOrWhiteSpace(cantidadTexto))
                    decimal.TryParse(cantidadTexto, NumberStyles.Any, CultureInfo.CurrentCulture, out cantidad);

                conceptos.Add(new DetalleRequisicion
                {
                    Partida = partida,
                    Cantidad = cantidad,
                    Unidad = unidad,
                    Descripcion = descripcion,
                    NoPartida = noParte
                });
            }

            return conceptos;
        }

        public async Task<string> AutorizarYDescargarArchivoAsync(string idRequisicion, string nombreArchivoRemoto, string firmaPath)
        {
            try
            {
                if (string.IsNullOrEmpty(nombreArchivoRemoto))
                {
                    throw new Exception("El nombre del archivo remoto es nulo o está vacío.");
                }

                string directorioLimpio = _directorioRemotoRequisiciones.TrimEnd('/');
                string archivoLimpio = nombreArchivoRemoto.TrimStart('/');
                string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
                string soloNombreArchivo = Path.GetFileName(nombreArchivoRemoto);
                string rutaLocalTemporal = Path.Combine(Path.GetTempPath(), soloNombreArchivo);
                using (WebClient client = new WebClient())
                {
                    client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
                    client.DownloadFile(urlRemota, rutaLocalTemporal);
                }

                using (var workbook = new XLWorkbook(rutaLocalTemporal))
                {
                    var ws = workbook.Worksheet(1);

                    if (!string.IsNullOrWhiteSpace(firmaPath))
                    {
                        string urlFirmaWeb = $"http://enlaceferroviario.com{firmaPath}";

                        using (var webClient = new WebClient())
                        {
                            webClient.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                            byte[] imageBytes = webClient.DownloadData(urlFirmaWeb);

                            if (imageBytes != null && imageBytes.Length > 0)
                            {
                                using (var ms = new MemoryStream(imageBytes))
                                {
                                    var image = ws.AddPicture(ms);
                                    image.Name = "FirmaAutorizante";
                                    image.MoveTo(ws.Cell(66, 5));
                                    image.WithSize(140, 50);
                                }
                            }
                        }
                    }
                    ws.Protect("");
                    workbook.Save();
                }

                SubirArchivoPorFtp(rutaLocalTemporal, nombreArchivoRemoto);
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    var requisicionDb = await context.Requisiciones
                        .Include(r => r.IdAtencionNavigation)
                        .FirstOrDefaultAsync(r => r.IdRequisicion == idRequisicion);

                    if (requisicionDb != null)
                    {
                        requisicionDb.Estatus = "EN ESPERA DE SER ATENDIDA";
                        await context.SaveChangesAsync();
                    }
                }

                return rutaLocalTemporal;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al autorizar el archivo: {ex.Message}", ex);
            }
        }

        public async Task<string> NoAutorizarAsync(string idRequisicion)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                var requisicionDb = await context.Requisiciones
                            .Include(r => r.IdAtencionNavigation)
                            .FirstOrDefaultAsync(r => r.IdRequisicion == idRequisicion);

                if (requisicionDb != null)
                {
                    requisicionDb.Estatus = "NO AUTORIZADA";
                    await context.SaveChangesAsync();
                    return "No se autorizo la requisicion";
                }
            }

            return "No se encontró la requisición";
        }

        private void SubirArchivoPorFtp(string rutaLocal, string nombreRemoto)
        {
            string directorioLimpio = _directorioRemotoRequisiciones.TrimEnd('/');
            string archivoLimpio = nombreRemoto.TrimStart('/');
            string urlDestino = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(urlDestino);
            request.Method = WebRequestMethods.Ftp.UploadFile;
            request.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
            request.UseBinary = true;
            request.UsePassive = true;
            byte[] fileContents = File.ReadAllBytes(rutaLocal);
            request.ContentLength = fileContents.Length;
            using (Stream requestStream = request.GetRequestStream())
            {
                requestStream.Write(fileContents, 0, fileContents.Length);
            }
        }

        public bool NuevaRequisicion(int idSolicitante, int idAutorizante, int idAtencion,
                                   int idUbicacion, DateOnly fechaRequisicion, string tipoRequisicion,
                                   string empresa, string estatus, string rutaArchivoLocal,
                                   string nombreArchivoRemoto, string idEconomico, string gradoPrioridad, int consecutivoForzado)
        {
            try
            {
                if (!string.IsNullOrEmpty(rutaArchivoLocal) && File.Exists(rutaArchivoLocal))
                {
                    SubirArchivoPorFtp(rutaArchivoLocal, nombreArchivoRemoto);
                }
                else
                {
                    throw new FileNotFoundException("El archivo local a subir no existe o la ruta está vacía.");
                }

                string idRequisicionGenerado = $"{empresa} - RC - {consecutivoForzado:D3} - {idUbicacion} - {_fechaActual:yyyy}";

                // Uso de scope temporal exclusivo para guardar la requisición
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    var nuevaRequisicion = new Requisicione
                    {
                        IdRequisicion = idRequisicionGenerado,
                        IdUbicacion = idUbicacion,
                        Consecutivo = consecutivoForzado,
                        FechaRequisicion = fechaRequisicion,
                        TipoRequisicion = tipoRequisicion,
                        Empresa = empresa,
                        Estatus = estatus,
                        ArchivoReq = nombreArchivoRemoto,
                        IdSolicitante = idSolicitante,
                        IdAutorizante = idAutorizante,
                        IdAtencion = idAtencion,
                        IdEconomico = idEconomico,
                        GradoPrioridad = gradoPrioridad
                    };

                    context.Requisiciones.Add(nuevaRequisicion);
                    context.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al procesar la nueva requisición: {ex.Message}");
            }
        }

        public async Task<bool> LiquidarRequisicionAsync(string idRequisicion)
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    var requisicionDb = await context.Requisiciones
                        .FirstOrDefaultAsync(r => r.IdRequisicion == idRequisicion);

                    if (requisicionDb != null)
                    {
                        requisicionDb.Estatus = "EN ESPERA DE SER LIQUIDADA";
                        await context.SaveChangesAsync();
                        return true;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al liquidar la requisición: {ex.Message}", ex);
            }
        }

        public async Task<bool> LiquidarRequisicionSinOCAsync(string idRequisicion)
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    var requisicionDb = await context.Requisiciones
                        .FirstOrDefaultAsync(r => r.IdRequisicion == idRequisicion);

                    if (requisicionDb != null)
                    {
                        requisicionDb.Estatus = "LIQUIDADA";
                        await context.SaveChangesAsync();
                        return true;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al liquidar la requisición: {ex.Message}", ex);
            }
        }

        public async Task<bool> LiquidarProcesoRequisicionAsync(string idRequisicion)
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    var requisicionDb = await context.Requisiciones
                        .FirstOrDefaultAsync(r => r.IdRequisicion == idRequisicion);

                    if (requisicionDb != null)
                    {
                        requisicionDb.Estatus = "EN PROCESO DE SER LIQUIDADA";
                        await context.SaveChangesAsync();
                        return true;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al liquidar la requisición: {ex.Message}", ex);
            }
        }

        public async Task<string?> ObtenerEconomicoAsync(string idRequisicion)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                return await context.Requisiciones
                    .AsNoTracking()
                    .Where(r => r.IdRequisicion == idRequisicion)
                    .Select(r => r.IdEconomico)
                    .FirstOrDefaultAsync();
            }
        }

        public async Task<List<RequisicionListDto>> ObtenerRequisicionesAsync(int idUsuario)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                return await context.Requisiciones
                    .Where(r => r.IdAutorizante == idUsuario && r.Estatus == "EN ESPERA DE SER AUTORIZADA")
                    .Include(r => r.IdSolicitanteNavigation)
                    .Include(r => r.IdUbicacionNavigation)
                    .Include(r => r.IdAtencionNavigation)
                    .Include(r => r.IdAutorizanteNavigation)
                    .OrderByDescending(r => r.FechaRequisicion)
                    .Select(r => new RequisicionListDto
                    {
                        IdRequisicion = r.IdRequisicion,
                        FechaRequisicion = (DateOnly)r.FechaRequisicion,
                        Empresa = r.Empresa,
                        IdEconomico = r.IdEconomico,
                        Estatus = r.Estatus,
                        TipoRequisicion = r.TipoRequisicion,
                        GradoPrioridad = r.GradoPrioridad,
                        Ubicacion = r.IdUbicacionNavigation != null ? r.IdUbicacionNavigation.Ubicacion : "N/A",
                        Solicitante = r.IdSolicitanteNavigation != null ? r.IdSolicitanteNavigation.NombreCompleto : "N/A",
                        Autorizante = r.IdAutorizanteNavigation != null ? r.IdAutorizanteNavigation.NombreCompleto : "N/A",
                        Atencion = r.IdAtencionNavigation != null ? r.IdAtencionNavigation.NombreCompleto : "N/A",
                        CorreoAtencion = r.IdAtencionNavigation != null ? r.IdAtencionNavigation.Correoe : string.Empty,
                        CorreoSolicitante = r.IdSolicitanteNavigation != null ? r.IdSolicitanteNavigation.Correoe : string.Empty,
                        ArchivoReq = r.ArchivoReq
                    })
                    .ToListAsync();
            }
        }

        public async Task<List<RequisicionListDto>> ObtenerTodasRequisicionesAsync()
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                return await context.Requisiciones
                    .Where(r => r.Estatus != "FANTASMA")
                    .OrderByDescending(r => r.FechaRequisicion)
                    .Include(r => r.IdSolicitanteNavigation)
                    .Include(r => r.IdUbicacionNavigation)
                    .Include(r => r.IdAtencionNavigation)
                    .Include(r => r.IdAutorizanteNavigation)
                    .OrderByDescending(r => r.FechaRequisicion)
                    .Select(r => new RequisicionListDto
                    {
                        IdRequisicion = r.IdRequisicion,
                        IdEconomico = r.IdEconomico,
                        FechaRequisicion = (DateOnly)r.FechaRequisicion,
                        Empresa = r.Empresa,
                        GradoPrioridad = r.GradoPrioridad,
                        Estatus = r.Estatus,
                        Ubicacion = r.IdUbicacionNavigation != null ? r.IdUbicacionNavigation.Ubicacion : "N/A",
                        Solicitante = r.IdSolicitanteNavigation != null ? r.IdSolicitanteNavigation.NombreCompleto : "N/A",
                        Autorizante = r.IdAutorizanteNavigation != null ? r.IdAutorizanteNavigation.NombreCompleto : "N/A",
                        Atencion = r.IdAtencionNavigation != null ? r.IdAtencionNavigation.NombreCompleto : "N/A",
                        ArchivoReq = r.ArchivoReq
                    })
                    .ToListAsync();
            }
        }

        public async Task<List<Requisicione>> ObtenerRequisicionesPorIdsAsync(string[] ids)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                return await context.Requisiciones
                    .Where(r => ids.Contains(r.IdRequisicion))
                    .Include(r => r.IdSolicitanteNavigation)
                    .Include(r => r.IdUbicacionNavigation)
                    .ToListAsync();
            }
        }

        public void DescargarYAbrirArchivoExcel(string nombreArchivoRemoto)
        {
            try
            {
                if (string.IsNullOrEmpty(nombreArchivoRemoto))
                {
                    throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));
                }

                string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
                string directorioLimpio = _directorioRemotoRequisiciones.TrimEnd('/');
                string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
                string soloNombreArchivo = Path.GetFileName(nombreArchivoRemoto);
                string rutaLocalTemporal = Path.Combine(Path.GetTempPath(), soloNombreArchivo);
                using (WebClient client = new WebClient())
                {
                    client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
                    client.DownloadFile(urlRemota, rutaLocalTemporal);
                }
                if (File.Exists(rutaLocalTemporal))
                {
                    Process.Start(new ProcessStartInfo(rutaLocalTemporal) { UseShellExecute = true });
                }
                else
                {
                    throw new FileNotFoundException("No se pudo descargar el archivo temporal desde el FTP.");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error en DescargarYAbrirArchivoExcel: {ex.Message}", ex);
            }
        }
    }
}