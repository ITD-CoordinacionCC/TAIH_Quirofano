namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>
/// Atributos de POST api/interna/cirugias/{folioCirugia}/consumos (QX-10.1). Según el tipo:
/// MATERIAL lleva claveArticulo y cantidad; MEDICAMENTO, descripcion y cantidad; SANGRE, el
/// folioEntrega y el unidadUid de una unidad.
/// </summary>
public sealed record RegistrarConsumoRequest(
    string? Tipo, string? ClaveArticulo, string? Descripcion, int? Cantidad, string? FolioEntrega, Guid? UnidadUid, Guid? CirculanteUuid);
