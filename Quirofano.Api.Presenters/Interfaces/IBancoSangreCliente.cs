using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Banco de Sangre (ENV-005 y ENV-006).</summary>
public interface IBancoSangreCliente
{
    /// <summary>Pide la sangre de la cirugía; el valor es el folio de Banco de Sangre (QX-03.5).</summary>
    Task<RespuestaModulo<string>> SolicitarSangreAsync(PedidoSangre pedido, CancellationToken cancelacion);

    /// <summary>Unidades disponibles del componente (QX-06.4, ENV-005); 0 es disponibilidad confirmada en cero.</summary>
    Task<RespuestaModulo<int?>> ConsultarDisponibilidadAsync(ConsultaDisponibilidad consulta, CancellationToken cancelacion);
}
