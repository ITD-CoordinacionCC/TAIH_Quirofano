namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Un pedido de reposición con el folio y el estado que dio Almacén (QX-18).</summary>
public sealed record RequisicionResponse(
    Guid Clave,
    string FolioRequisicion,
    string EstadoAlmacen,
    Guid SolicitanteUuid,
    string Responsable,
    DateTime RegistradaEn,
    List<ArticuloRequisicionResponse> Articulos);

public sealed record ArticuloRequisicionResponse(string ClaveArticulo, int Cantidad, string Unidad);
