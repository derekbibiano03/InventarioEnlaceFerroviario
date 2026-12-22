using Inventario.Core.DTOs;
using Inventario.Core.DTOs.Requisicion;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text;

namespace Inventario.Core.Services.Adq_Serv.OrdenesCompra
{
    public class OrdenCompraService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private DateTime _fechaActual = DateTime.Now;

        private readonly string _hostFtp;
        private readonly string _usuarioFtp;
        private readonly string _contrasenaFtp;
        private readonly string _directorioRemotoOrdenesCompra;
        private readonly string _directorioRemotoRequisiciones;

        public OrdenCompraService(IServiceScopeFactory scopeFactory, IOptions<FtpSettings> ftpSettings)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

            var settings = ftpSettings.Value;
            _hostFtp = settings.Host;
            _usuarioFtp = settings.Usuario;
            _usuarioFtp = settings.Usuario;
            _contrasenaFtp = settings.Contrasena;
            _directorioRemotoOrdenesCompra = "servidor/ArchivosEconomicos/OrdenesCompra";
            _directorioRemotoRequisiciones = settings.DirectorioRemotoRequisiciones;
        }

        public string DescargarArchivoExcelTemporal(string nombreArchivoRemoto)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));

            string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
            string directorioLimpio = _directorioRemotoOrdenesCompra.TrimEnd('/');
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
            string directorioLimpio = _directorioRemotoOrdenesCompra.TrimEnd('/');
            string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";
            string soloNombreArchivo = Path.GetFileName(archivoLimpio);
            string rutaLocalTemporal = Path.Combine(Path.GetTempPath(), soloNombreArchivo);

            using var client = new WebClient();
            client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
            await client.DownloadFileTaskAsync(new Uri(urlRemota), rutaLocalTemporal);

            return rutaLocalTemporal;
        }

        private void SubirArchivoPorFtp(string rutaLocal, string nombreRemoto)
        {
            string directorioLimpio = _directorioRemotoOrdenesCompra.TrimEnd('/');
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
        public bool NuevaOrdenCompra(string idRequisicion, int idUbicacion, int idProveedor,
                     string empresa, string noCotizacion, string rutaArchivoLocal,
                     string nombreArchivoRemoto, string idDivisa, out string idOrdenCompraGenerada, decimal total)
        {
            if (string.IsNullOrWhiteSpace(empresa))
                throw new ArgumentException("La empresa es obligatoria.", nameof(empresa));

            if (string.IsNullOrWhiteSpace(idDivisa))
                throw new ArgumentException("La empresa es obligatoria.", nameof(idDivisa));

            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es obligatorio.", nameof(nombreArchivoRemoto));

            if (string.IsNullOrWhiteSpace(rutaArchivoLocal) || !File.Exists(rutaArchivoLocal))
                throw new FileNotFoundException("El archivo local a subir no existe o la ruta está vacía.", rutaArchivoLocal);

            bool archivoSubido = false;

            try
            {
                SubirArchivoPorFtp(rutaArchivoLocal, nombreArchivoRemoto);
                archivoSubido = true;

                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    var nuevaOrdenCompra = new Data.Models.OrdenesCompra
                    {
                        IdOrdenCompra = string.Empty,
                        IdRequisicion = string.IsNullOrWhiteSpace(idRequisicion) ? null : idRequisicion,
                        IdUbicacion = idUbicacion,
                        IdProveedor = idProveedor,
                        Empresa = empresa.Trim(),
                        NoCotizacion = noCotizacion,
                        ArchivoOrdenCompra = nombreArchivoRemoto,
                        Estatus = "EN ESPERA DE SER ATENDIDA",
                        IdDivisa = idDivisa,
                        Total = total
                    };

                    context.OrdenesCompras.Add(nuevaOrdenCompra);
                    context.SaveChanges();

                    string? idReal = !string.IsNullOrWhiteSpace(nuevaOrdenCompra.IdOrdenCompra)
                        ? nuevaOrdenCompra.IdOrdenCompra
                        : context.OrdenesCompras
                            .AsNoTracking()
                            .Where(o => o.ArchivoOrdenCompra == nombreArchivoRemoto)
                            .Select(o => o.IdOrdenCompra)
                            .FirstOrDefault();

                    if (string.IsNullOrWhiteSpace(idReal))
                        throw new InvalidOperationException("No se pudo obtener el id_orden_compra generado en la base de datos.");

                    idOrdenCompraGenerada = idReal;
                }

                return true;
            }
            catch (Exception ex)
            {
                if (archivoSubido)
                {
                    EliminarArchivoPorFtp(nombreArchivoRemoto);
                }

                var sb = new StringBuilder();
                Exception? actual = ex;
                while (actual != null)
                {
                    sb.AppendLine(actual.Message);
                    actual = actual.InnerException;
                }

                throw new InvalidOperationException($"Error al guardar la orden de compra:\n{sb}", ex);
            }
        }

        public bool GuardarDetallesOrdenCompra(string idOrdenCompra, IEnumerable<DetalleRequisicion> detalles)
        {
            if (string.IsNullOrWhiteSpace(idOrdenCompra))
                throw new ArgumentException("El id de la orden de compra es obligatorio.", nameof(idOrdenCompra));

            if (detalles == null)
                throw new ArgumentNullException(nameof(detalles));

            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    foreach (var item in detalles)
                    {
                        if (item.IdMaterial <= 0)
                            throw new InvalidOperationException($"El concepto '{item.Descripcion}' no tiene un IdMaterial válido.");

                        var detalleEntity = new AdquisicionesDetalle
                        {
                            IdMaterial = item.IdMaterial,
                            IdOrdenCompra = idOrdenCompra,
                            Precio = item.PrecioUnitario,
                            Cantidad = item.Cantidad
                        };

                        context.AdquisicionesDetalles.Add(detalleEntity);
                    }

                    context.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error al guardar los detalles de la orden de compra: {ex.Message}", ex);
            }
        }


        public async Task<List<Data.Models.OrdenesCompra>> ObtenerOrdenesCompra()
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    return await context.OrdenesCompras
                        .Include(r => r.IdProveedorNavigation)
                        .Include(r => r.IdRequisicionNavigation)
                        .Include(r => r.IdUbicacionNavigation)
                        .Select(r => new Data.Models.OrdenesCompra
                        {
                            IdOrdenCompra = r.IdOrdenCompra,
                            IdRequisicion = r.IdRequisicion,
                            Empresa = r.Empresa,
                            Estatus = r.Estatus,
                            GradoPrioridad = r.IdRequisicionNavigation != null ? r.IdRequisicionNavigation.GradoPrioridad : null,
                            Ubicacion = r.IdUbicacionNavigation != null ? r.IdUbicacionNavigation.Ubicacion : "N/A",
                            Proveedor = r.IdProveedorNavigation != null ? r.IdProveedorNavigation.RazonSocial : "SIN IDENTIFICAR",
                            NoCotizacion = r.NoCotizacion,
                            ArchivoReq = r.IdRequisicionNavigation != null ? r.IdRequisicionNavigation.ArchivoReq : null,
                            ArchivoOrdenCompra = r.ArchivoOrdenCompra
                        })
                        .ToListAsync();
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error al Obtener las ordenes de compra: {ex.Message}", ex);
            }
        }

        public void DescargarYAbrirArchivoExcelOrdenCompra(string nombreArchivoRemoto)
        {
            try
            {
                if (string.IsNullOrEmpty(nombreArchivoRemoto))
                {
                    throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));
                }

                string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
                string directorioLimpio = _directorioRemotoOrdenesCompra.TrimEnd('/');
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


        public void DescargarYAbrirArchivoExcelRequisicion(string nombreArchivoRemoto)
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

        public async Task<bool> LiquidarOCAsync(string idOrdenCompra)
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                    var ordenCompraDb = await context.OrdenesCompras
                        .FirstOrDefaultAsync(r => r.IdOrdenCompra == idOrdenCompra);

                    if (ordenCompraDb != null)
                    {
                        ordenCompraDb.Estatus = "LIQUIDADA";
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


        private void EliminarArchivoPorFtp(string nombreRemoto)
        {
            try
            {
                string directorioLimpio = _directorioRemotoOrdenesCompra.TrimEnd('/');
                string archivoLimpio = nombreRemoto.TrimStart('/');
                string urlArchivo = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";

                FtpWebRequest request = (FtpWebRequest)WebRequest.Create(urlArchivo);
                request.Method = WebRequestMethods.Ftp.DeleteFile;
                request.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
                request.UsePassive = true;

                using FtpWebResponse response = (FtpWebResponse)request.GetResponse();
            }
            catch
            {
                // Evita ocultar la excepción original si el borrado de respaldo falla
            }
        }

        public bool OrdenCompraDetallesAlta(int idMaterial, string idOrdenCompra, decimal precio, decimal cantidad)
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    var nuevosDetallesAdq = new AdquisicionesDetalle
                    {
                        IdMaterial = idMaterial,
                        IdOrdenCompra = idOrdenCompra,
                        Precio = precio,
                        Cantidad = cantidad,

                    };

                    context.AdquisicionesDetalles.Add(nuevosDetallesAdq);
                    context.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al procesar la nueva requisición: {ex.Message}");
            }
        }

        public async Task<List<Data.Models.OrdenesCompra>> ObtenerRequisicionesAsync(int idUsuario)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();
                return await context.OrdenesCompras
                    .Include(r => r.IdProveedorNavigation)
                    .Include(r => r.IdRequisicionNavigation)
                    .Include(r => r.IdUbicacionNavigation)
                    .OrderByDescending(r => r.IdRequisicion)
                    .Select(r => new Data.Models.OrdenesCompra
                    {
                        IdRequisicion = r.IdRequisicion,
                        Empresa = r.Empresa,
                        NoCotizacion = r.NoCotizacion,
                        Ubicacion = r.IdUbicacionNavigation != null ? r.IdUbicacionNavigation.Ubicacion : "N/A",
                        Proveedor = r.IdProveedorNavigation != null ? r.IdProveedorNavigation.Contacto : "N/A",
                        ArchivoOrdenCompra = r.ArchivoOrdenCompra
                    })
                    .ToListAsync();
            }
        }

        public void DescargarArchivoPorFtp(string nombreArchivoRemoto, bool esRequisicion, string rutaDestinoLocal)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));

            if (string.IsNullOrWhiteSpace(rutaDestinoLocal))
                throw new ArgumentException("La ruta de destino local es obligatoria.", nameof(rutaDestinoLocal));

            string directorioBase = esRequisicion ? _directorioRemotoRequisiciones : _directorioRemotoOrdenesCompra;
            string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
            string directorioLimpio = directorioBase.TrimEnd('/');
            string urlRemota = $"{_hostFtp.TrimEnd('/')}/{directorioLimpio}/{archivoLimpio}";

            using WebClient client = new WebClient();
            client.Credentials = new NetworkCredential(_usuarioFtp, _contrasenaFtp);
            client.DownloadFile(urlRemota, rutaDestinoLocal);
        }

    }
}
