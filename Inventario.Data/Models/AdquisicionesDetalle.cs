using System;
using System.Collections.Generic;

namespace Inventario.Data.Models;

public partial class AdquisicionesDetalle
{
    public int IdDetalleAdquisicion { get; set; }

    public int? IdMaterial { get; set; }

    public string? IdOrdenCompra { get; set; }

    public decimal? Precio { get; set; }

    public decimal? Cantidad { get; set; }

    public virtual CatalogoMateriale? IdMaterialNavigation { get; set; }

    public virtual OrdenesCompra? IdOrdenCompraNavigation { get; set; }
}
