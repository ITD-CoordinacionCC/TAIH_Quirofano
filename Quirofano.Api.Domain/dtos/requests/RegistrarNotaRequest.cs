namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/nota-postoperatoria (QX-09.1). piezasPatologia acepta [] o null.</summary>
public sealed record RegistrarNotaRequest(
    string? ProcedimientoRealizado,
    string? Hallazgos,
    int? SangradoMl,
    string? Complicaciones,
    List<string?>? PiezasPatologia,
    Guid? CirujanoUuid);
