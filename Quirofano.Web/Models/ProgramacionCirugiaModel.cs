namespace Quirofano.Web.Models;

/// <summary>Sala, horario, estado y último movimiento de una cirugía (QX-04).</summary>
public sealed record ProgramacionCirugiaModel(
    string FolioCirugia,
    string Estado,
    string ClaveSala,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string? MotivoCancelacion,
    MovimientoCirugiaModel? UltimoMovimiento);

/// <summary>Última reprogramación, suspensión o retraso.</summary>
public sealed record MovimientoCirugiaModel(string Tipo, string Motivo, DateTime Fecha);
