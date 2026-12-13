using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IRequisicionesRepository : IRepository<RequisicionAlmacen>
{
    /// <summary>Los pedidos del solicitante sin confirmar ni rechazar, con sus artículos.</summary>
    Task<List<RequisicionAlmacen>> ConsultarPendientesAsync(DbConnection conexion, Guid solicitanteUuid, CancellationToken cancelacion);

    /// <summary>Guarda el pedido y regresa su id; sus artículos se guardan aparte, en la misma transacción.</summary>
    Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion);

    Task InsertarArticulosAsync(DbTransaction transaccion, long requisicionId, List<ArticuloRequisicion> articulos, CancellationToken cancelacion);

    /// <summary>Marca el pedido cuyos datos rechazó Almacén.</summary>
    Task RechazarAsync(DbConnection conexion, long requisicionId, CancellationToken cancelacion);

    /// <summary>Guarda el id y el folio con los que Almacén recibió el pedido.</summary>
    Task ConfirmarAsync(DbConnection conexion, long requisicionId, SolicitudRecibida recibida, CancellationToken cancelacion);
}
