using Npgsql;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Crea una sola vez por ejecución la base exclusiva de pruebas, con los mismos scripts de
/// database/scripts, y carga las cuentas de prueba. Nunca usa la base de desarrollo.
/// QX_PRUEBAS_CONEXION apunta a un PostgreSQL 18 con un usuario que puede crear bases.
/// </summary>
public static class BaseDatosPruebas
{
    public const string VariableConexion = "QX_PRUEBAS_CONEXION";
    private const string Nombre = "quirofano_pruebas";
    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static string? conexion;

    public static async Task<string> PrepararAsync()
    {
        await Candado.WaitAsync();
        try
        {
            conexion ??= await CrearAsync();
            return conexion;
        }
        finally
        {
            Candado.Release();
        }
    }

    private static async Task<string> CrearAsync()
    {
        var servidor = Environment.GetEnvironmentVariable(VariableConexion)
            ?? throw new InvalidOperationException(
                $"Falta la variable de entorno {VariableConexion} con la conexión al PostgreSQL de pruebas.");

        await using (var administrador = new NpgsqlConnection(servidor))
        {
            await administrador.OpenAsync();
            await EjecutarAsync(administrador, $"DROP DATABASE IF EXISTS {Nombre} WITH (FORCE)");
            await EjecutarAsync(administrador, $"CREATE DATABASE {Nombre}");
        }

        var cadena = new NpgsqlConnectionStringBuilder(servidor) { Database = Nombre }.ConnectionString;
        await using var baseDatos = new NpgsqlConnection(cadena);
        await baseDatos.OpenAsync();
        foreach (var script in Directory.GetFiles(DirectorioScripts(), "*.sql").Order(StringComparer.Ordinal))
        {
            await EjecutarAsync(baseDatos, await File.ReadAllTextAsync(script));
        }

        await EjecutarAsync(baseDatos, CuentasPrueba.Sql);
        return cadena;
    }

    private static async Task EjecutarAsync(NpgsqlConnection conexionAbierta, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexionAbierta);
        await comando.ExecuteNonQueryAsync();
    }

    private static string DirectorioScripts()
    {
        var directorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(directorio.FullName, "database", "scripts")))
        {
            directorio = directorio.Parent
                ?? throw new DirectoryNotFoundException("No se encontró database/scripts en el repositorio.");
        }

        return Path.Combine(directorio.FullName, "database", "scripts");
    }
}
