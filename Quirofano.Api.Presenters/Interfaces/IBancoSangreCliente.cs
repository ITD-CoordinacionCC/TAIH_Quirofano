using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Banco de Sangre (ENV-005 a ENV-009).</summary>
public interface IBancoSangreCliente
{
    /// <summary>Pide la sangre de la cirugía; el valor es el folio de Banco de Sangre (QX-03.5).</summary>
    Task<RespuestaModulo<string>> SolicitarSangreAsync(PedidoSangre pedido, CancellationToken cancelacion);

    /// <summary>Unidades disponibles del componente (QX-06.4, ENV-005); 0 es disponibilidad confirmada en cero.</summary>
    Task<RespuestaModulo<int?>> ConsultarDisponibilidadAsync(ConsultaDisponibilidad consulta, CancellationToken cancelacion);

    /// <summary>
    /// ENV-009: avisa que la unidad se transfundió. El valor es false si Banco de Sangre la rechaza
    /// (no es de esa entrega o los datos no son válidos).
    /// </summary>
    Task<RespuestaModulo<bool>> AvisarTransfusionAsync(TransfusionSangre transfusion, CancellationToken cancelacion);

    /// <summary>Pedido urgente durante la cirugía, sobre la reserva (QX-11.1, ENV-008); el valor es el folio del adicional.</summary>
    Task<RespuestaModulo<string>> PedirAdicionalAsync(string folioReserva, PedidoAdicionalSangre pedido, CancellationToken cancelacion);

    /// <summary>
    /// Libera el saldo de la solicitud de sangre al suspender o cancelar (QX-04.2 y QX-04.3,
    /// ENV-007). Responde si Banco de Sangre la aceptó o si ya estaba entregada completa.
    /// </summary>
    Task<RespuestaModulo<bool>> CancelarSolicitudAsync(string folio, CancelacionSangre cancelacion, CancellationToken token);
}
