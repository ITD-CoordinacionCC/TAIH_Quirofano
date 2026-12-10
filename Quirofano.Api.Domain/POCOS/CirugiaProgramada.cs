namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con su sala, su horario y su último movimiento (QX-04).</summary>
public sealed class CirugiaProgramada
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long SolicitudId { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public string ClaveSala { get; init; } = string.Empty;

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }

    public string? MotivoCancelacion { get; init; }

    public string? TipoMovimiento { get; init; }

    public string? MotivoMovimiento { get; init; }

    public DateTime? FechaMovimiento { get; init; }
}
