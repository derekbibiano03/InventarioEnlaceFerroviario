using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Core.Services.UbicacionProyecto
{
    public class UbicacionProyeectoService
    {
        private readonly InventarioContext _context;

        public UbicacionProyeectoService(InventarioContext context)
        {
            _context = context;
        }

        public List<CatalogoUbicacionesProyecto> ObtenerUbicaciones()
        {
            var resultado = _context.CatalogoUbicacionesProyectos.OrderBy(x => x.Ubicacion).ToList();
            return resultado;
        }

        public List<CatalogoUbicacionesProyecto> ObtenerUbicacionesConSiglas()
        {
            return _context.CatalogoUbicacionesProyectos
                .AsNoTracking()
                .Where(x => !string.IsNullOrWhiteSpace(x.Siglas))
                .OrderBy(x => x.Ubicacion)
                .ToList();
        }

        public string? ObtenerSiglas(int idUbicacion)
        {
            return _context.CatalogoUbicacionesProyectos
                .AsNoTracking()
                .Where(e => e.IdUbicacion == idUbicacion)
                .Select(e => e.Siglas)
                .FirstOrDefault();
        }

        public string? ObtenerNombreUbi(int idUbicacion)
        {
            return _context.CatalogoUbicacionesProyectos
                .AsNoTracking()
                .Where(e => e.IdUbicacion == idUbicacion)
                .Select(e => e.NombreProyecto)
                .FirstOrDefault();
        }
    }
}
