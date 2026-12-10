using System.Data.Common;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Context;

public sealed class Conexiones(IConfiguration configuracion) : IConexiones, IAsyncDisposable
{
    public const string Lectura = "Lectura";

    private readonly NpgsqlDataSource lectura =
        NpgsqlDataSource.Create(configuracion.GetConnectionString(Lectura)!);

    public async Task<DbConnection> AbrirLecturaAsync(CancellationToken cancelacion) =>
        await lectura.OpenConnectionAsync(cancelacion);

    public ValueTask DisposeAsync() => lectura.DisposeAsync();
}
