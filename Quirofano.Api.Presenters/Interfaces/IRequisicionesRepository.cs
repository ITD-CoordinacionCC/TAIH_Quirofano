using System.Data.Common;
using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IRequisicionesRepository : IRepository<RequisicionAlmacen>
{
    /// <summary>Guarda el pedido y regresa su id; sus artículos se guardan aparte, en la misma transacción.</summary>
    Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion);

    Task InsertarArticulosAsync(DbTransaction transaccion, long requisicionId, List<ArticuloRequisicion> articulos, CancellationToken cancelacion);
}
