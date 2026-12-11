using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>Repositorio que falla a mitad del guardado del pedido: el encabezado ya se insertó, pero sus artículos no.</summary>
public sealed class RequisicionesRepositoryQueFalla : IRequisicionesRepository
{
    private readonly RequisicionesRepository real = new();

    public Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, requisicion, cancelacion);

    public Task InsertarArticulosAsync(DbTransaction transaccion, long requisicionId, List<ArticuloRequisicion> articulos, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");

    public Task<List<RequisicionAlmacen>> ConsultarRecientesAsync(DbConnection conexion, CancellationToken cancelacion) =>
        real.ConsultarRecientesAsync(conexion, cancelacion);
}
