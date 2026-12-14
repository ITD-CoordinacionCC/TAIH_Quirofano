using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Farmacia (ENV-010).</summary>
public interface IFarmaciaCliente
{
    /// <summary>Pide el kit quirúrgico de medicamentos (QX-22.1).</summary>
    Task<RespuestaModulo<DespachoRespondido>> PedirKitAsync(PedidoFarmacia pedido, CancellationToken cancelacion);
}
