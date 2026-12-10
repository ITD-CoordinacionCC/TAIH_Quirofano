namespace Quirofano.Api.Domain.POCOS;

/// <summary>Solicitud con su cirugía, si ya se programó (REC-001, consulta por folio).</summary>
public sealed class EstadoSolicitud
{
    public string FolioSolicitud { get; init; } = string.Empty;

    public string FolioReferencia { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public string? MotivoRechazo { get; init; }

    public string? FolioCirugia { get; init; }

    public string? EstadoCirugia { get; init; }

    public string? ClaveSala { get; init; }

    public DateTime? InicioProgramado { get; init; }

    public DateTime? FinProgramado { get; init; }

    public string? TipoMovimiento { get; init; }

    public string? MotivoMovimiento { get; init; }

    public DateTime? FechaMovimiento { get; init; }
}
