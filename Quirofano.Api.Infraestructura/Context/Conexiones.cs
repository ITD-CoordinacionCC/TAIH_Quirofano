using System.Data.Common;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Context;

public sealed class Conexiones(IConfiguration configuracion) : IConexiones, IAsyncDisposable
{
    public const string Escritura = "Escritura";
    public const string Lectura = "Lectura";

    private readonly NpgsqlDataSource escritura =
        NpgsqlDataSource.Create(configuracion.GetConnectionString(Escritura)!);

    private readonly NpgsqlDataSource lectura =
        NpgsqlDataSource.Create(configuracion.GetConnectionString(Lectura)!);

    public async Task<DbConnection> AbrirEscrituraAsync(CancellationToken cancelacion) =>
        await escritura.OpenConnectionAsync(cancelacion);

    public async Task<DbConnection> AbrirLecturaAsync(CancellationToken cancelacion) =>
        await lectura.OpenConnectionAsync(cancelacion);

    public async ValueTask DisposeAsync()
    {
        await escritura.DisposeAsync();
        await lectura.DisposeAsync();
    }
}
