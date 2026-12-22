using Inventario.Core.DTOs;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace Inventario.Core.Services.Adq_Serv.Pagos
{
    public class PagosService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly string _hostFtp;
        private readonly string _usuarioFtp;
        private readonly string _contrasenaFtp;
        private readonly string _directorioRemotoPagos;

        public PagosService(IServiceScopeFactory scopeFactory, IOptions<FtpSettings> ftpSettings) 
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

            var settings = ftpSettings.Value;
            _hostFtp = settings.Host;
            _usuarioFtp = settings.Usuario;
            _usuarioFtp = settings.Usuario;
            _contrasenaFtp = settings.Contrasena;
            _directorioRemotoPagos = "servidor/ArchivosEconomicos/Pagos";
        }

        public string DescargarArchivoExcelTemporal(string nombreArchivoRemoto)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivoRemoto))
                throw new ArgumentException("El nombre del archivo remoto es nulo o está vacío.", nameof(nombreArchivoRemoto));

            string archivoLimpio = nombreArchivoRemoto.Replace("\\", "/").TrimStart('/');
            string directorioLimpio = _directorioRemotoPagos.TrimEnd('/');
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
            string directorioLimpio = _directorioRemotoPagos.TrimEnd('/');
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
            string directorioLimpio = _directorioRemotoPagos.TrimEnd('/');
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

        public bool NuevoPagoOrdenCompra(string idOrdenCompra, string rutaArchivoLocal, string nombreArchivoRemoto, decimal monto)
        {
            if (string.IsNullOrWhiteSpace(idOrdenCompra))
                throw new ArgumentException("Es obligatorio indicar el ID de la orden de compra.", nameof(idOrdenCompra));

            if (monto <= 0)
                throw new ArgumentException("El monto debe ser mayor a cero.", nameof(monto));

            bool archivoSubido = false;
            try
            {
                SubirArchivoPorFtp(rutaArchivoLocal, nombreArchivoRemoto);
                archivoSubido = true;

                using (var scope = _scopeFactory.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<InventarioContext>();

                    var ordenCompra = context.OrdenesCompras
                        .Include(o => o.IdPagos)
                        .FirstOrDefault(o => o.IdOrdenCompra == idOrdenCompra.Trim());

                    if (ordenCompra == null)
                        throw new InvalidOperationException($"No se encontró la orden de compra con ID '{idOrdenCompra}'.");

                    var nuevoPago = new Data.Models.Pago
                    {
                        Monto = monto,
                        Archivo = nombreArchivoRemoto 
                    };

                    ordenCompra.IdPagos.Add(nuevoPago);
                    context.SaveChanges();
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

                throw new InvalidOperationException($"Error al guardar el pago de la orden de compra:\n{sb}", ex);
            }
        }

        private void EliminarArchivoPorFtp(string nombreRemoto)
        {
            try
            {
                string directorioLimpio = _directorioRemotoPagos.TrimEnd('/');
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
               
            }
        }
    }
}
