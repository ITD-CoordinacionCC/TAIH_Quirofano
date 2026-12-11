using System.Text;
using Npgsql;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Huella del contenido de todas las tablas, para comprobar que un rechazo no guardó ni cambió nada.
/// La bitácora de accesos queda fuera, porque también registra los rechazos (REC-003).
/// </summary>
public static class FotoBaseDatos
{
    private const string Tablas = """
        SELECT tablename FROM pg_tables
        WHERE schemaname = 'public' AND tablename <> 'bitacora_accesos'
        ORDER BY tablename
        """;

    public static async Task<string> TomarAsync(string cadenaConexion)
    {
        await using var conexion = new NpgsqlConnection(cadenaConexion);
        await conexion.OpenAsync();
        var foto = new StringBuilder();
        foreach (var tabla in await TablasAsync(conexion))
        {
            await using var comando = new NpgsqlCommand(
                $"""SELECT md5(coalesce(string_agg(t::text, ',' ORDER BY t::text), '')) FROM "{tabla}" t""", conexion);
            foto.Append(tabla).Append('=').Append(await comando.ExecuteScalarAsync()).Append(';');
        }

        return foto.ToString();
    }

    private static async Task<List<string>> TablasAsync(NpgsqlConnection conexion)
    {
        await using var comando = new NpgsqlCommand(Tablas, conexion);
        await using var lector = await comando.ExecuteReaderAsync();
        var tablas = new List<string>();
        while (await lector.ReadAsync())
        {
            tablas.Add(lector.GetString(0));
        }

        return tablas;
    }
}
