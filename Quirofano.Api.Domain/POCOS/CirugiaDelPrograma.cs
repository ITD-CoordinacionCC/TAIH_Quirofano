namespace Quirofano.Api.Domain.POCOS;

/// <summary>Una cirugía del programa del día, con su sala, su procedimiento y su paciente (QX-19.1).</summary>
public sealed class CirugiaDelPrograma
{
    public string Folio { get; init; } = string.Empty;

    public string ClaveSala { get; init; } = string.Empty;

    public string Procedimiento { get; init; } = string.Empty;

    public string TipoCirugia { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }

    public string Estado { get; init; } = string.Empty;
}

/// <summary>Qué cirugías se piden: las del día, y opcionalmente de una sala o un estado.</summary>
public sealed record FiltroPrograma(DateOnly Fecha, string? ClaveSala, string? Estado);
