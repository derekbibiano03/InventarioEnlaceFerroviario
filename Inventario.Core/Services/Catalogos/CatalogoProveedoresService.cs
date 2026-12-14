using Inventario.Core.DTOs;
using Inventario.Core.Services.Logs;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Core.Services.Catalogos
{
    public class CatalogoProveedoresService
    {
        private readonly InventarioContext _context;

        public CatalogoProveedoresService(InventarioContext context)
        {
            _context = context;
        }

        public List<CatalogoProveedore> ObtenerProveedores() 
        {
            var resultado = _context.CatalogoProveedores.ToList();
            return resultado;
        }

        public bool ValidarRFCDuplicado(string rfc)
        {
            bool existe = _context.CatalogoProveedores.Any(e => e.Rfc == rfc);
            return existe;
        }


        public bool RegistrarProveedor(CatalogoProveedore dto)
        {
            if (ValidarRFCDuplicado(dto.Rfc))
            {
                throw new Exception($"El RFC '{dto.Rfc}' ya se encuentra registrado.");
            }

            var modeloDb = new CatalogoProveedore
            {
                RazonSocial = dto.RazonSocial,
                NumeroTelefonico = dto.NumeroTelefonico,
                CorreoElectronico = dto.CorreoElectronico,
                Calle = dto.Calle,
                Numero = dto.Numero,
                Colonia = dto.Colonia,
                CodigoP = dto.CodigoP,
                Ciudad = dto.Ciudad,
                Estado = dto.Estado,
                Pais = dto.Pais,
                Rfc = dto.Rfc,
                Contacto = dto.Contacto

            };

            _context.CatalogoProveedores.Add(modeloDb);
            _context.SaveChanges();

            return true;
        }
    }
}
