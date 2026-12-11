using Npgsql;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Lee directo de la base de pruebas las filas de la bitácora de accesos de una IP (REC-003).</summary>
public static class AccesosRegistrados
{
    private const string Nulo = "null";

    private static readonly string Consulta =
        $"""
        SELECT to_char({AccesoApi.ColumnaFecha.Nombre}, 'YYYY-MM-DD"T"HH24:MI:SS'),
               coalesce({AccesoApi.ColumnaUsuario.Nombre}, '{Nulo}'), coalesce({AccesoApi.ColumnaRol.Nombre}, '{Nulo}'),
               {AccesoApi.ColumnaMetodo.Nombre}, {AccesoApi.ColumnaRuta.Nombre}, {AccesoApi.ColumnaCodigoRespuesta.Nombre}
        FROM {AccesoApi.Tabla}
        WHERE {AccesoApi.ColumnaIp.Nombre} = @ip
        ORDER BY {AccesoApi.ColumnaId.Nombre}
        """;

    /// <summary>El rol con que quedó cada petición de un usuario, con "null" si se registró sin rol.</summary>
    public static async Task<List<string>> RolesDeAsync(QuirofanoApiFactory factory, string usuario)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            $"SELECT coalesce({AccesoApi.ColumnaRol.Nombre}, '{Nulo}') FROM {AccesoApi.Tabla} WHERE {AccesoApi.ColumnaUsuario.Nombre} = @usuario",
            conexion);
        comando.Parameters.AddWithValue("usuario", usuario);
        await using var lector = await comando.ExecuteReaderAsync();
        var roles = new List<string>();
        while (await lector.ReadAsync())
        {
            roles.Add(lector.GetString(0));
        }

        return roles;
    }

    /// <summary>Cada fila como "fecha|usuario|rol|método|ruta|código", con "null" donde no hay dato.</summary>
    public static async Task<List<string>> ConsultarAsync(QuirofanoApiFactory factory, string ip)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(Consulta, conexion);
        comando.Parameters.AddWithValue("ip", ip);
        await using var lector = await comando.ExecuteReaderAsync();
        var filas = new List<string>();
        while (await lector.ReadAsync())
        {
            filas.Add(string.Join('|', Enumerable.Range(0, lector.FieldCount).Select(i => $"{lector.GetValue(i)}")));
        }

        return filas;
    }
}
