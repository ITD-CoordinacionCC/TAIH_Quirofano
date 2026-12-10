namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con su paciente, su reserva de cama y su procedimiento: lo que piden la entrega a Piso (QX-13) y la nota anestésica (QX-08).</summary>
public sealed class CirugiaConPaciente
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Clave pública de la cirugía: es la claveOrigen de la entrega en Piso (ENV-015).</summary>
    public Guid Clave { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public string? FolioReservaCama { get; init; }

    public string Procedimiento { get; init; } = string.Empty;

    /// <summary>Diagnóstico con el que llegó la solicitud; va en la nota postoperatoria (ENV-002).</summary>
    public string Diagnostico { get; init; } = string.Empty;

    public string Cie10 { get; init; } = string.Empty;
}

/// <summary>Lo que se manda a Piso al entregar al paciente (ENV-015).</summary>
public sealed record IngresoPostoperatorio(
    CirugiaConPaciente Cirugia, string TipoAnestesia, DateTime HoraSalidaSala, string Indicaciones, Guid EntregadoPorUuid);

/// <summary>
/// Respuesta de Piso a la entrega: el folio del ingreso, o el código del rechazo si la reserva de
/// cama no existe (404) o fue rechazada (409).
/// </summary>
public sealed record ResultadoIngreso(string? FolioIngreso, string? CodigoRechazo);
