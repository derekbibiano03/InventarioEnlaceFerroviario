using Inventario.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Inventario.Core.Services.Catalogos
{
    public class CatalogoDivisasService
    {
        private readonly InventarioContext _context;

        public CatalogoDivisasService(InventarioContext context)
        {
            _context = context;
        }

        public List<CatalogoDivisa> ObtenerDivisas() 
        {
            var resultado = _context.CatalogoDivisas.ToList();
            return resultado;
        }
    }
}
