namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/estudios-imagen (QX-12.1).</summary>
public sealed record PedirEstudioImagenRequest(string? Estudio, string? Indicaciones, Guid? CirujanoUuid);
