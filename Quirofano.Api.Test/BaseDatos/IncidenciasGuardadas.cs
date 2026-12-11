using Npgsql;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Lee directo de la base de pruebas las incidencias de una cirugía (QX-14).</summary>
public static class IncidenciasGuardadas
{
    private const string Consulta = """
        SELECT i.tipo || '|' || i.descripcion || '|' || i.folio_documento
        FROM incidencias_cirugia i
        JOIN cirugias c ON c.id = i.cirugia_id
        WHERE c.folio = @folio
        ORDER BY i.numero
        """;

    /// <summary>Cada incidencia como "tipo|descripción|folio del documento".</summary>
    public static async Task<List<string>> ConsultarAsync(QuirofanoApiFactory factory, string folioCirugia)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(Consulta, conexion);
        comando.Parameters.AddWithValue("folio", folioCirugia);
        await using var lector = await comando.ExecuteReaderAsync();
        var incidencias = new List<string>();
        while (await lector.ReadAsync())
        {
            incidencias.Add(lector.GetString(0));
        }

        return incidencias;
    }
}
