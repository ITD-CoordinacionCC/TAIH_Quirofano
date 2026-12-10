namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de PUT api/interna/cirugias/{folioCirugia}/conteo (QX-07.5).</summary>
public sealed record RegistrarConteoRequest(
    int? GasasEntregadas, int? GasasContadas, int? InstrumentalEntregado, int? InstrumentalContado, int? InstrumentalNoUtilizado);
