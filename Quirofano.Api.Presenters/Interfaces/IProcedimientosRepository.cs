using System.Data.Common;
using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IProcedimientosRepository : IRepository<Procedimiento>
{
    Task<List<Procedimiento>> ConsultarAsync(DbConnection conexion, CancellationToken cancelacion);
}
