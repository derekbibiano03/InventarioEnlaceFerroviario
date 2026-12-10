using System;
using System.Collections.Generic;

namespace Inventario.Data.Models;

public partial class CatalogoDivisa
{
    public string IdDivisa { get; set; } = null!;

    public string? Descripcion { get; set; }

    public virtual ICollection<OrdenesCompra> OrdenesCompras { get; set; } = new List<OrdenesCompra>();
}
