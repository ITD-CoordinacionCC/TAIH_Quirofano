namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/solicitudes-cirugia/{folioSolicitud}/programacion (QX-03.1).</summary>
/// <param name="InicioProgramado">Hora local sin zona; el fin lo calcula la duración estándar (QX-03.2).</param>
public sealed record ProgramarCirugiaRequest(string? ClaveSala, DateTime? InicioProgramado);
