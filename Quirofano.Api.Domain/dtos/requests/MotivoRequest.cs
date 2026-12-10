namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de la suspensión y la cancelación (QX-04.2 y QX-04.3): un motivo del catálogo.</summary>
public sealed record MotivoRequest(string? Motivo);
