using Inventario.Core.DTOs;
using Inventario.Core.DTOs.Requisicion;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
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

        public OrdenCompraService(IServiceScopeFactory scopeFactory, IOptions<FtpSettings> ftpSettings)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

            var settings = ftpSettings.Value;
            _hostFtp = settings.Host;
            _usuarioFtp = settings.Usuario;
            _usuarioFtp = settings.Usuario;
            _contrasenaFtp = settings.Contrasena;
            _directorioRemotoOrdenesCompra = "servidor/ArchivosEconomicos/OrdenesCompra";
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
                                     string nombreArchivoRemoto)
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

                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    var nuevaOrdenCompra = new Data.Models.OrdenesCompra
                    {
                        IdRequisicion = idRequisicion,
                        IdUbicacion = idUbicacion,
                        IdProveedor = idProveedor,
                        Empresa = empresa,
                        NoCotizacion = noCotizacion,
                        ArchivoOrdenCompra = nombreArchivoRemoto
                    };

                    context.OrdenesCompras.Add(nuevaOrdenCompra);
                    context.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Error al procesar la nueva requisición: {ex.Message}");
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

    }
}
