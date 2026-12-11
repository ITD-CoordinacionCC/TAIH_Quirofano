namespace Quirofano.Api.Domain.POCOS;

/// <summary>La sala que toca una acción de la bitácora, bloqueada para cambiar su estado.</summary>
public sealed class SalaBitacora
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Estado { get; init; } = string.Empty;
}

/// <summary>Un artículo del catálogo de Almacén (ENV-013).</summary>
public sealed record ArticuloAlmacen(string ClaveArticulo, string Tipo);

/// <summary>Qué acciones se piden en el reporte: las del día y, si se piden, de una sala, un equipo o un tipo (QX-15.6).</summary>
public sealed record FiltroBitacora(DateOnly Fecha, string? ClaveSala, string? Equipo, string? Tipo);

/// <summary>Una acción del reporte de la bitácora, con su sala y su equipo (QX-15.6).</summary>
public sealed class AccionBitacoraRegistrada
{
    public Guid Clave { get; init; }

    public string Tipo { get; init; } = string.Empty;

    public string? ClaveSala { get; init; }

    public string? ClaveArticulo { get; init; }

    public string? NumeroInventario { get; init; }

    public string? Observaciones { get; init; }

    public string? EstadoResultante { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
