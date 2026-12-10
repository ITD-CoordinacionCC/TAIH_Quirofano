using System.Data.Common;
using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ICuentasRepository : IRepository<Cuenta>
{
    Task<Cuenta?> ObtenerPorCredencialesAsync(
        DbConnection conexion, string clientId, string secreto, CancellationToken cancelacion);

    /// <summary>La cuenta activa del personal del módulo con ese client_id; null si no existe o está inactiva.</summary>
    Task<Cuenta?> ObtenerActivaAsync(DbConnection conexion, DbTransaction transaccion, string clientId, CancellationToken cancelacion);
}
