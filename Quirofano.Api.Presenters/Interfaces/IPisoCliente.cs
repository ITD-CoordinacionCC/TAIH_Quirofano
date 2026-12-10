using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Piso Hospitalario (ENV-014).</summary>
public interface IPisoCliente
{
    /// <summary>
    /// Reserva la cama de recuperación (QX-03.6). El valor es el folio de la reserva, o null si
    /// Piso respondió 409 porque el paciente ya está hospitalizado.
    /// </summary>
    Task<RespuestaModulo<string>> ReservarCamaAsync(PedidoCama pedido, CancellationToken cancelacion);
}
