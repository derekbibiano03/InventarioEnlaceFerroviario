using DocumentFormat.OpenXml.Office2013.Excel;
using Inventario.Core.DTOs.Materiales;
using Inventario.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Core.Services.Catalogos
{
    public class CatalogoMateriales
    {
        private readonly InventarioContext _context;

        public CatalogoMateriales(InventarioContext context)
        {
            _context = context;
        }

        private static string? NormalizarFk(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

        private static string? NormalizarTexto(string? valor, bool mayusculas = false)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            string limpio = valor.Trim();
            return mayusculas ? limpio.ToUpper() : limpio;
        }

        private void ValidarClavesForaneas(CatalogoMateriale material)
        {
            if (material.IdClasificacion is not null &&
                !_context.CatalogoClasificaciones.Any(x => x.IdClasificacion == material.IdClasificacion))
            {
                throw new InvalidOperationException(
                    $"La clasificación '{material.IdClasificacion}' no existe en el catálogo.");
            }

            if (material.IdSubclasificacion is not null &&
                !_context.CatalogoSubclasificaciones.Any(x => x.IdSubclasificacion == material.IdSubclasificacion))
            {
                throw new InvalidOperationException(
                    $"La subclasificación '{material.IdSubclasificacion}' no existe en el catálogo.");
            }

            if (material.IdGrupo is not null &&
                !_context.CatalogoGrupos.Any(x => x.IdGrupo == material.IdGrupo))
            {
                throw new InvalidOperationException(
                    $"El grupo '{material.IdGrupo}' no existe en el catálogo.");
            }
        }

        private CatalogoMateriale ConstruirEntidad(
            string descripcionCorta,
            string descripcionCompleta,
            string? noParte,
            string? grupo,
            string? clasificacion,
            string? subclasificacion,
            string? unidadMedida,
            string? detalles)
        {
            var material = new CatalogoMateriale
            {
                DescripcionCorta = NormalizarTexto(descripcionCorta, mayusculas: true),
                DescripcionLarga = NormalizarTexto(descripcionCompleta, mayusculas: true),
                NoParte = NormalizarTexto(noParte, mayusculas: true),
                IdGrupo = NormalizarFk(grupo),
                IdClasificacion = NormalizarFk(clasificacion),
                IdSubclasificacion = NormalizarFk(subclasificacion),
                UnidadMedida = NormalizarTexto(unidadMedida, mayusculas: true),
                Detalles = NormalizarTexto(detalles)
            };

            ValidarClavesForaneas(material);
            return material;
        }

        public List<MaterialesDto> ObtenerMaterialInfo()
        {
            var resultado = _context.CatalogoMateriales
                .Include(e => e.IdClasificacionNavigation)
                .Include(e => e.IdSubclasificacionNavigation)
                .Include(e => e.IdGrupoNavigation)
                .Select(e => new MaterialesDto
                {
                    IdMaterial = e.IdMaterial,
                    DescripcionCorta = e.DescripcionCorta,
                    DescripcionLarga = e.DescripcionLarga,
                    NoParte = e.NoParte,
                    UnidadMedida = e.UnidadMedida,
                    Detalles = e.Detalles,
                    Grupo = e.IdGrupoNavigation != null ? e.IdGrupoNavigation.DescripcionGrupo : "SIN ASIGNAR A UNA MAQUINA",
                    Clasificacion = e.IdClasificacionNavigation != null ? e.IdClasificacionNavigation.Descripcion : "SIN CLASIFICAR",
                    Subclasificacion = e.IdSubclasificacionNavigation != null ? e.IdSubclasificacionNavigation.Descripcion : "SIN SUBCLASIFICAR"
                })
                .ToList();
            return resultado;
        }

        public List<CatalogoClasificacione> ObtenerClasificaciones()
        {
            var resultado = _context.CatalogoClasificaciones
                .Select(e => new CatalogoClasificacione
                {
                    IdClasificacion = e.IdClasificacion,
                    Descripcion = e.Descripcion
                })
                .ToList();
            return resultado;
        }

        public List<CatalogoSubclasificacione> ObtenerSubClasificaciones()
        {
            var resultado = _context.CatalogoSubclasificaciones
                .Select(e => new CatalogoSubclasificacione
                {
                    IdSubclasificacion = e.IdSubclasificacion,
                    Descripcion = e.Descripcion
                })
                .ToList();
            return resultado;
        }

        public CatalogoMateriale CrearMaterial(
            string descripcionCorta,
            string descripcionCompleta,
            string NoParte,
            string Grupo,
            string Clasificacion,
            string Subclasificacion,
            string UnidadMedida,
            string Detalles)
        {
            var nuevoMaterial = ConstruirEntidad(
                descripcionCorta,
                descripcionCompleta,
                NoParte,
                Grupo,
                Clasificacion,
                Subclasificacion,
                UnidadMedida,
                Detalles);

            _context.CatalogoMateriales.Add(nuevoMaterial);
            _context.SaveChanges();
            return nuevoMaterial;
        }

        public bool NuevoMaterial(
            string descripcionCorta,
            string descripcionCompleta,
            string NoParte,
            string Grupo,
            string Clasificacion,
            string Subclasificacion,
            string UnidadMedida,
            string Detalles)
        {
            var nuevoMaterial = ConstruirEntidad(
                descripcionCorta,
                descripcionCompleta,
                NoParte,
                Grupo,
                Clasificacion,
                Subclasificacion,
                UnidadMedida,
                Detalles);

            _context.CatalogoMateriales.Add(nuevoMaterial);
            _context.SaveChanges();
            return true;
        }

        public MaterialesDto? ObtenerMaterialPorId(int idMaterial)
        {
            return _context.CatalogoMateriales
                .AsNoTracking()
                .Where(e => e.IdMaterial == idMaterial)
                .Select(e => new MaterialesDto
                {
                    IdMaterial = e.IdMaterial,
                    DescripcionCorta = e.DescripcionCorta,
                    DescripcionLarga = e.DescripcionLarga,
                    NoParte = e.NoParte,
                    UnidadMedida = e.UnidadMedida,
                    Detalles = e.Detalles,
                    Grupo = e.IdGrupoNavigation != null ? e.IdGrupoNavigation.DescripcionGrupo : "SIN ASIGNAR A UNA MAQUINA",
                    Clasificacion = e.IdClasificacionNavigation != null ? e.IdClasificacionNavigation.Descripcion : "SIN CLASIFICAR",
                    Subclasificacion = e.IdSubclasificacionNavigation != null ? e.IdSubclasificacionNavigation.Descripcion : "SIN SUBCLASIFICAR"
                })
                .FirstOrDefault();
        }

        public List<MaterialesDto> ObtenerMaterialInfoOC(int pagina = 0, int tamanoPagina = 50, string? filtro = null)
        {
            var query = _context.CatalogoMateriales
                .AsNoTracking()
                .AsQueryable();
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                query = query.Where(e =>
                    (e.NoParte != null && e.NoParte.Contains(filtro)) ||
                    (e.DescripcionCorta != null && e.DescripcionCorta.Contains(filtro)));
            }
            return query
                .OrderBy(e => e.IdMaterial)
                .Skip(pagina * tamanoPagina)
                .Take(tamanoPagina)
                .Select(e => new MaterialesDto
                {
                    IdMaterial = e.IdMaterial,
                    DescripcionCorta = e.DescripcionCorta,
                    DescripcionLarga = e.DescripcionLarga,
                    NoParte = e.NoParte,
                    UnidadMedida = e.UnidadMedida,
                    Detalles = e.Detalles,
                    Grupo = e.IdGrupoNavigation != null ? e.IdGrupoNavigation.DescripcionGrupo : "SIN ASIGNAR A UNA MAQUINA",
                    Clasificacion = e.IdClasificacionNavigation != null ? e.IdClasificacionNavigation.Descripcion : "SIN CLASIFICAR",
                    Subclasificacion = e.IdSubclasificacionNavigation != null ? e.IdSubclasificacionNavigation.Descripcion : "SIN SUBCLASIFICAR"
                })
                .ToList();
        }
    }
}