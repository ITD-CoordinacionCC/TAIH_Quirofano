using Npgsql;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Lee directo de la base de pruebas los pedidos de reposición de un solicitante (QX-18).</summary>
public static class RequisicionesGuardadas
{
    private static readonly string Consulta =
        $"""
        SELECT r.{RequisicionAlmacen.ColumnaClave.Nombre},
               a.{ArticuloRequisicion.ColumnaClaveArticulo.Nombre} || ':' || a.{ArticuloRequisicion.ColumnaCantidad.Nombre} || ':' || a.{ArticuloRequisicion.ColumnaUnidad.Nombre}
        FROM {RequisicionAlmacen.Tabla} r
        LEFT JOIN {ArticuloRequisicion.Tabla} a ON a.{ArticuloRequisicion.ColumnaRequisicionId.Nombre} = r.{RequisicionAlmacen.ColumnaId.Nombre}
        WHERE r.{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre} = @solicitante
        ORDER BY r.{RequisicionAlmacen.ColumnaId.Nombre}, a.id
        """;

    /// <summary>Cada pedido con su clave y sus artículos como "clave:cantidad:unidad".</summary>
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
                pedidos.Add(new Guardada(clave, []));
            }

            if (!await lector.IsDBNullAsync(1))
            {
                pedidos[^1].Articulos.Add(lector.GetString(1));
            }
        }

        return pedidos;
    }

    public sealed record Guardada(Guid Clave, List<string> Articulos);
}
