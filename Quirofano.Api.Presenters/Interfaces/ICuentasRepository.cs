using System.Data.Common;
using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ICuentasRepository : IRepository<Cuenta>
{
    Task<Cuenta?> ObtenerPorCredencialesAsync(
        DbConnection conexion, string clientId, string secreto, CancellationToken cancelacion);
}
