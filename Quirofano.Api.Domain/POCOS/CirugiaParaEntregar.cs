namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con lo que la entrega a Piso necesita de ella, de su solicitud y de su procedimiento (QX-13).</summary>
public sealed class CirugiaParaEntregar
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
}

/// <summary>Lo que se manda a Piso al entregar al paciente (ENV-015).</summary>
public sealed record IngresoPostoperatorio(
    CirugiaParaEntregar Cirugia, string TipoAnestesia, DateTime HoraSalidaSala, string Indicaciones, Guid EntregadoPorUuid);

/// <summary>
/// Respuesta de Piso a la entrega: el folio del ingreso, o el código del rechazo si la reserva de
/// cama no existe (404) o fue rechazada (409).
/// </summary>
public sealed record ResultadoIngreso(string? FolioIngreso, string? CodigoRechazo);
