using Npgsql;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Crea una sola vez por ejecución una base exclusiva de pruebas, con los mismos scripts de
/// database/scripts, y carga sus datos de prueba. Nunca usa la base de desarrollo.
/// QX_PRUEBAS_CONEXION apunta a un PostgreSQL 18 con un usuario que puede crear bases.
/// Cada proyecto de pruebas usa su propia base, porque los proyectos corren en paralelo.
/// Quirofano.Web.Test enlaza este mismo archivo.
/// </summary>
public static class BaseDatosPruebas
{
    public const string VariableConexion = "QX_PRUEBAS_CONEXION";
    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static readonly Dictionary<string, string> Conexiones = [];

    public static async Task<string> PrepararAsync(string nombre, string datosSql)
    {
        await Candado.WaitAsync();
        try
        {
            if (!Conexiones.TryGetValue(nombre, out var conexion))
            {
                conexion = await CrearAsync(nombre, datosSql);
                Conexiones[nombre] = conexion;
            }

            return conexion;
        }
        finally
        {
            Candado.Release();
        }
    }

    private static async Task<string> CrearAsync(string nombre, string datosSql)
    {
        var servidor = Environment.GetEnvironmentVariable(VariableConexion)
            ?? throw new InvalidOperationException(
                $"Falta la variable de entorno {VariableConexion} con la conexión al PostgreSQL de pruebas.");

        await using (var administrador = new NpgsqlConnection(servidor))
        {
            await administrador.OpenAsync();
            await EjecutarAsync(administrador, $"DROP DATABASE IF EXISTS {nombre} WITH (FORCE)");
            await EjecutarAsync(administrador, $"CREATE DATABASE {nombre}");
        }

        var cadena = new NpgsqlConnectionStringBuilder(servidor) { Database = nombre }.ConnectionString;
        await using var baseDatos = new NpgsqlConnection(cadena);
        await baseDatos.OpenAsync();
        foreach (var script in Directory.GetFiles(DirectorioScripts(), "*.sql").Order(StringComparer.Ordinal))
        {
            await EjecutarAsync(baseDatos, await File.ReadAllTextAsync(script));
        }

        await EjecutarAsync(baseDatos, datosSql);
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
