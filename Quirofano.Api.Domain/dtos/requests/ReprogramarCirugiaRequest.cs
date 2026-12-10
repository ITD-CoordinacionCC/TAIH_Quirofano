namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/reprogramacion (QX-04.1).</summary>
/// <param name="InicioProgramado">Hora local sin zona; la cirugía conserva su duración.</param>
public sealed record ReprogramarCirugiaRequest(string? ClaveSala, DateTime? InicioProgramado, string? Motivo);
