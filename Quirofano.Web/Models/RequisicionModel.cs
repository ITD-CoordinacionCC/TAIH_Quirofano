using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Un pedido de reposición con el folio que dio Almacén (QX-18).</summary>
public sealed record RequisicionModel(
    Guid Clave,
    string FolioRequisicion,
    string EstadoAlmacen,
    Guid SolicitanteUuid,
    string Responsable,
    DateTime RegistradaEn,
    List<ArticuloRequisicionModel> Articulos);

public sealed record ArticuloRequisicionModel(string? ClaveArticulo, int? Cantidad, string? Unidad);

/// <summary>Formulario del pedido de reposición (QX-18.1); la API valida los artículos.</summary>
public sealed class RequisicionForm
{
    [Required(ErrorMessage = "Falta el UUID de quien pide la reposición.")]
    [Display(Name = "UUID de quien pide")]
    public Guid? SolicitanteUuid { get; set; }

    public List<ArticuloRequisicionForm> Articulos { get; set; } = [];
}

public sealed class ArticuloRequisicionForm
{
    public string? ClaveArticulo { get; set; }

    public int? Cantidad { get; set; }

    public string? Unidad { get; set; }

    public bool Vacio => string.IsNullOrWhiteSpace(ClaveArticulo) && Cantidad is null && string.IsNullOrWhiteSpace(Unidad);
}
