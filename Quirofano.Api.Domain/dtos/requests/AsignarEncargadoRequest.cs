namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de PUT api/interna/cirugias/{folioCirugia}/verificacion/encargado (QX-06.1).</summary>
public sealed record AsignarEncargadoRequest(string? PersonalUuid);
