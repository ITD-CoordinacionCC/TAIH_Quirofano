namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/sangre/adicionales (QX-11.1).</summary>
public sealed record PedirSangreRequest(string? Componente, int? Unidades);
