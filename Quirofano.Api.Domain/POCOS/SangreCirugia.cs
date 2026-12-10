namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con el folio de su reserva de sangre (QX-03.5), para pedir más durante la cirugía (QX-11).</summary>
public sealed class CirugiaConReserva
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public string? FolioBancoSangre { get; init; }
}

/// <summary>ENV-008: POST api/v1/solicitudes/{folio}/adicionales, JSON sin "data".</summary>
public sealed record PedidoAdicionalSangre(Guid UidSolicitudOrigen, string Componente, int Cantidad, string Prioridad);

/// <summary>Un folio de Banco de Sangre de la cirugía y el uidCancelacionOrigen con que se libera (ENV-007).</summary>
public sealed record FolioSangre(string Folio, Guid Uid);
