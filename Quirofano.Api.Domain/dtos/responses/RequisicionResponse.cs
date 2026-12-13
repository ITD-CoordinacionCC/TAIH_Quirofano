namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Un pedido de reposición con el folio que dio Almacén (QX-18).</summary>
public sealed record RequisicionResponse(
    Guid Clave,
    string FolioRequisicion,
    Guid SolicitanteUuid,
    string Responsable,
    DateTime RegistradaEn,
    List<ArticuloRequisicionResponse> Articulos);

public sealed record ArticuloRequisicionResponse(string ClaveArticulo, int Cantidad);
