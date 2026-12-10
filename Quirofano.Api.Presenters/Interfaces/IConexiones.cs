using System.Data.Common;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Abre las conexiones a la base: escritura (principal) para commands y lectura (réplica) para queries.</summary>
public interface IConexiones
{
    Task<DbConnection> AbrirEscrituraAsync(CancellationToken cancelacion);

    Task<DbConnection> AbrirLecturaAsync(CancellationToken cancelacion);
}
