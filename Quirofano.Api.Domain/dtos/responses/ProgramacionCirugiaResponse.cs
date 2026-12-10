namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// La cirugía con su sala, su horario y su estado tras reprogramarla, suspenderla o cancelarla
/// (QX-04). ultimoMovimiento es la última reprogramación, suspensión o retraso; motivoCancelacion
/// va en null si no está cancelada.
/// </summary>
public sealed record ProgramacionCirugiaResponse(
    string FolioCirugia,
    string Estado,
    string ClaveSala,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string? MotivoCancelacion,
    MovimientoResponse? UltimoMovimiento);
