using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Piso Hospitalario (ENV-014 y ENV-015).</summary>
public interface IPisoCliente
{
    /// <summary>
    /// Reserva la cama de recuperación (QX-03.6). El valor es el folio de la reserva, o null si
    /// Piso respondió 409 porque el paciente ya está hospitalizado.
    /// </summary>
    Task<RespuestaModulo<string>> ReservarCamaAsync(PedidoCama pedido, CancellationToken cancelacion);

    /// <summary>
    /// Entrega al paciente para su recuperación (QX-13.1). Si Piso la recibe trae el folio del
    /// ingreso; si la reserva de cama no existe o fue rechazada, el código del rechazo.
    /// </summary>
    Task<RespuestaModulo<ResultadoIngreso>> EntregarPacienteAsync(IngresoPostoperatorio ingreso, CancellationToken cancelacion);
}
