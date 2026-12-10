namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/salas (type "sala").</summary>
public sealed record RegistrarSalaRequest(string? ClaveSala, string? Nombre, string? Tipo, string? Estado);
