using System;
using System.Collections.Generic;

namespace Inventario.Data.Models;

public partial class ProveedorMaterial
{
    public int IdProveedorMaterial { get; set; }

    public int? IdMaterial { get; set; }

    public int? IdProveedor { get; set; }

    public virtual CatalogoMateriale? IdMaterialNavigation { get; set; }

    public virtual CatalogoProveedore? IdProveedorNavigation { get; set; }
}
