using Npgsql;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Lee directo de la base de pruebas los pedidos de reposición de un solicitante (QX-18).</summary>
public static class RequisicionesGuardadas
{
    private static readonly string Consulta =
        $"""
        SELECT r.{RequisicionAlmacen.ColumnaClave.Nombre}, r.{RequisicionAlmacen.ColumnaBorradorId.Nombre},
               r.{RequisicionAlmacen.ColumnaIdAlmacen.Nombre}, r.{RequisicionAlmacen.ColumnaFolioAlmacen.Nombre},
               a.{ArticuloRequisicion.ColumnaClaveArticulo.Nombre} || ':' || a.{ArticuloRequisicion.ColumnaCantidad.Nombre},
               r.{RequisicionAlmacen.ColumnaRechazada.Nombre}
        FROM {RequisicionAlmacen.Tabla} r
        LEFT JOIN {ArticuloRequisicion.Tabla} a ON a.{ArticuloRequisicion.ColumnaRequisicionId.Nombre} = r.{RequisicionAlmacen.ColumnaId.Nombre}
        WHERE r.{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre} = @solicitante
        ORDER BY r.{RequisicionAlmacen.ColumnaId.Nombre}, a.id
        """;

    /// <summary>Cada pedido con sus artículos como "clave:cantidad".</summary>
    public static async Task<List<Guardada>> ConsultarAsync(QuirofanoApiFactory factory, string solicitante)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(Consulta, conexion);
        comando.Parameters.AddWithValue("solicitante", Guid.Parse(solicitante));
        await using var lector = await comando.ExecuteReaderAsync();
        var pedidos = new List<Guardada>();
        while (await lector.ReadAsync())
        {
            var clave = lector.GetGuid(0);
            if (pedidos.Count == 0 || pedidos[^1].Clave != clave)
            {
                pedidos.Add(new Guardada(
                    clave,
                    lector.GetGuid(1).ToString(),
                    await lector.IsDBNullAsync(2) ? null : lector.GetGuid(2).ToString(),
                    await lector.IsDBNullAsync(3) ? null : lector.GetString(3),
                    lector.GetBoolean(5),
                    []));
            }

            if (!await lector.IsDBNullAsync(4))
            {
                pedidos[^1].Articulos.Add(lector.GetString(4));
            }
        }

        return pedidos;
    }

    public sealed record Guardada(Guid Clave, string BorradorId, string? IdAlmacen, string? Folio, bool Rechazada, List<string> Articulos);
}
