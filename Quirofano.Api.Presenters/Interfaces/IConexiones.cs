using System.Data.Common;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Abre las conexiones a la base: lectura (réplica) para queries.</summary>
public interface IConexiones
{
    Task<DbConnection> AbrirLecturaAsync(CancellationToken cancelacion);
}
