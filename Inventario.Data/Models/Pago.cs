using System;
using System.Collections.Generic;

namespace Inventario.Data.Models;

public partial class Pago
{
    public int IdPago { get; set; }

    public string? Archivo { get; set; }

    public decimal? Monto { get; set; }

    public virtual ICollection<OrdenesCompra> IdOrdenCompras { get; set; } = new List<OrdenesCompra>();
}
