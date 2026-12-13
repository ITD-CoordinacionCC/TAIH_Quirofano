using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>Repositorio que falla a mitad del guardado del pedido: el encabezado ya se insertó, pero sus artículos no.</summary>
public sealed class RequisicionesRepositoryQueFalla : IRequisicionesRepository
{
    private readonly RequisicionesRepository real = new();

    public Task<List<RequisicionAlmacen>> ConsultarPendientesAsync(DbConnection conexion, Guid solicitanteUuid, CancellationToken cancelacion) =>
        real.ConsultarPendientesAsync(conexion, solicitanteUuid, cancelacion);

    public Task RechazarAsync(DbConnection conexion, long requisicionId, CancellationToken cancelacion) =>
        real.RechazarAsync(conexion, requisicionId, cancelacion);

    public Task ConfirmarAsync(DbConnection conexion, long requisicionId, SolicitudRecibida recibida, CancellationToken cancelacion) =>
        real.ConfirmarAsync(conexion, requisicionId, recibida, cancelacion);

    public Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, requisicion, cancelacion);

    public Task InsertarArticulosAsync(DbTransaction transaccion, long requisicionId, List<ArticuloRequisicion> articulos, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
