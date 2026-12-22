using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Inventario.Data.Models;

public partial class OrdenesCompra
{
    public string IdOrdenCompra { get; set; } = null!;

    public string? IdRequisicion { get; set; }

    public int? IdUbicacion { get; set; }

    public int? IdProveedor { get; set; }

    public string? Empresa { get; set; }

    public string? NoCotizacion { get; set; }

    public string? ArchivoOrdenCompra { get; set; }

    public int? Consecutivo { get; set; }

    [NotMapped]
    public string Proveedor { get; set; }
    [NotMapped]
    public string Ubicacion { get; set; }
    [NotMapped]
    public string? Estatus { get; set; }
    [NotMapped]
    public string? GradoPrioridad { get; set; }
    [NotMapped]
    public string? ArchivoReq { get; set; }

    public string? IdDivisa { get; set; }

    public decimal? Total { get; set; }

    public virtual ICollection<AdquisicionesDetalle> AdquisicionesDetalles { get; set; } = new List<AdquisicionesDetalle>();

    public virtual CatalogoDivisa? IdDivisaNavigation { get; set; }

    public virtual CatalogoProveedore? IdProveedorNavigation { get; set; }

    public virtual Requisicione? IdRequisicionNavigation { get; set; }

    public virtual CatalogoUbicacionesProyecto? IdUbicacionNavigation { get; set; }

    public virtual ICollection<Pago> IdPagos { get; set; } = new List<Pago>();
}
