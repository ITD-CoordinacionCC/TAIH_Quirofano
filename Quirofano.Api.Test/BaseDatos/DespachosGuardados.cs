using Npgsql;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Lee directo de la base de pruebas los pedidos a Farmacia de una cirugía (QX-22).</summary>
public static class DespachosGuardados
{
    private const string Consulta = """
        SELECT d.folio_despacho, d.folio_referencia, d.alergias_validadas,
               m.clave_medicamento || '|' || m.dosis || '|' || m.via_administracion || '|' || m.cantidad
        FROM despachos_farmacia d
        JOIN cirugias c ON c.id = d.cirugia_id
        LEFT JOIN despacho_medicamentos m ON m.despacho_id = d.id
        WHERE c.folio = @folio
        ORDER BY d.id, m.id
        """;

    /// <summary>Cada pedido con sus folios y sus medicamentos como "clave|dosis|vía|cantidad".</summary>
    public static async Task<List<Guardado>> ConsultarAsync(QuirofanoApiFactory factory, string folioCirugia)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(Consulta, conexion);
        comando.Parameters.AddWithValue("folio", folioCirugia);
        await using var lector = await comando.ExecuteReaderAsync();
        var pedidos = new List<Guardado>();
        while (await lector.ReadAsync())
        {
            var folio = lector.GetString(0);
            if (pedidos.Count == 0 || pedidos[^1].FolioDespacho != folio)
            {
                pedidos.Add(new Guardado(folio, lector.GetString(1), lector.GetBoolean(2), []));
            }

            if (!await lector.IsDBNullAsync(3))
            {
                pedidos[^1].Medicamentos.Add(lector.GetString(3));
            }
        }

        return pedidos;
    }

    public sealed record Guardado(string FolioDespacho, string FolioReferencia, bool AlergiasValidadas, List<string> Medicamentos);
}
