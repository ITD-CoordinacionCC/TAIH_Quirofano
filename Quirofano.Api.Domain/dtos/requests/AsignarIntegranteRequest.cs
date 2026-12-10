namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/equipo (QX-05.1).</summary>
public sealed record AsignarIntegranteRequest(Guid? PersonalUuid, string? Rol);
