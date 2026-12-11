namespace Quirofano.Api.Domain.POCOS;

/// <summary>Lo que la programación necesita de la solicitud y de su procedimiento (QX-03).</summary>
public sealed class SolicitudPorProgramar
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Clave pública de la solicitud: sirve como clave de origen con Banco de Sangre y Piso.</summary>
    public Guid Clave { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public string TipoCirugia { get; init; } = string.Empty;

    public bool RequiereSangre { get; init; }

    public string? ComponenteSangre { get; init; }

    public short? UnidadesSangre { get; init; }

    /// <summary>Para la prioridad de una emergencia (QX-21.1); null si el módulo de origen no la sabe.</summary>
    public short? EdadPaciente { get; init; }

    public bool? PacienteEmbarazada { get; init; }

    /// <summary>Duración estándar del procedimiento (QX-03.2).</summary>
    public short DuracionMinutos { get; init; }
}
