namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/requisiciones (QX-18.1): quién pide y los artículos.</summary>
public sealed record RegistrarRequisicionRequest(Guid? SolicitanteUuid, List<ArticuloRequisicionRequest>? Articulos);

public sealed record ArticuloRequisicionRequest(string? ClaveArticulo, int? Cantidad, string? Unidad);
