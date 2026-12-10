using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ISangreTransoperatoriaRepository : IRepository<PedidoSangreAdicional>
{
    /// <summary>La cirugía con el folio de su reserva de sangre; null si no existe.</summary>
    Task<CirugiaConReserva?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>Los pedidos urgentes de la cirugía, en el orden en que se hicieron.</summary>
    Task<List<PedidoSangreAdicional>> ConsultarPedidosAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    Task InsertarAsync(DbConnection conexion, PedidoSangreAdicional pedido, CancellationToken cancelacion);
}
