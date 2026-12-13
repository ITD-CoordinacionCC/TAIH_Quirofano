using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class RequisicionesRepository : Repository<RequisicionAlmacen>, IRequisicionesRepository
{
    private static readonly string Pendientes =
        $"""
        SELECT r.{RequisicionAlmacen.ColumnaId.Nombre} AS {nameof(RequisicionAlmacen.Id)},
               r.{RequisicionAlmacen.ColumnaClave.Nombre} AS {nameof(RequisicionAlmacen.Clave)},
               r.{RequisicionAlmacen.ColumnaBorradorId.Nombre} AS {nameof(RequisicionAlmacen.BorradorId)},
               r.{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre} AS {nameof(RequisicionAlmacen.SolicitanteUuid)},
               r.{RequisicionAlmacen.ColumnaResponsable.Nombre} AS {nameof(RequisicionAlmacen.Responsable)},
               r.{RequisicionAlmacen.ColumnaRegistradaEn.Nombre} AS {nameof(RequisicionAlmacen.RegistradaEn)},
               a.{ArticuloRequisicion.ColumnaClaveArticulo.Nombre} AS {nameof(ArticuloRequisicion.ClaveArticulo)},
               a.{ArticuloRequisicion.ColumnaCantidad.Nombre} AS {nameof(ArticuloRequisicion.Cantidad)}
        FROM {RequisicionAlmacen.Tabla} r
        JOIN {ArticuloRequisicion.Tabla} a ON a.{ArticuloRequisicion.ColumnaRequisicionId.Nombre} = r.{RequisicionAlmacen.ColumnaId.Nombre}
        WHERE r.{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre} = @{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre}
            AND r.{RequisicionAlmacen.ColumnaFolioAlmacen.Nombre} IS NULL
            AND NOT r.{RequisicionAlmacen.ColumnaRechazada.Nombre}
        ORDER BY r.{RequisicionAlmacen.ColumnaId.Nombre}, a.id
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {RequisicionAlmacen.Tabla} ({RequisicionAlmacen.ColumnaClave.Nombre}, {RequisicionAlmacen.ColumnaBorradorId.Nombre},
            {RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre}, {RequisicionAlmacen.ColumnaResponsable.Nombre},
            {RequisicionAlmacen.ColumnaRegistradaEn.Nombre})
        VALUES (@{RequisicionAlmacen.ColumnaClave.Nombre}, @{RequisicionAlmacen.ColumnaBorradorId.Nombre},
            @{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre}, @{RequisicionAlmacen.ColumnaResponsable.Nombre},
            @{RequisicionAlmacen.ColumnaRegistradaEn.Nombre})
        RETURNING {RequisicionAlmacen.ColumnaId.Nombre}
        """;

    private static readonly string Rechazar =
        $"""
        UPDATE {RequisicionAlmacen.Tabla}
        SET {RequisicionAlmacen.ColumnaRechazada.Nombre} = true
        WHERE {RequisicionAlmacen.ColumnaId.Nombre} = @{RequisicionAlmacen.ColumnaId.Nombre}
        """;

    private static readonly string Confirmar =
        $"""
        UPDATE {RequisicionAlmacen.Tabla}
        SET {RequisicionAlmacen.ColumnaIdAlmacen.Nombre} = @{RequisicionAlmacen.ColumnaIdAlmacen.Nombre},
            {RequisicionAlmacen.ColumnaFolioAlmacen.Nombre} = @{RequisicionAlmacen.ColumnaFolioAlmacen.Nombre}
        WHERE {RequisicionAlmacen.ColumnaId.Nombre} = @{RequisicionAlmacen.ColumnaId.Nombre}
        """;

    private static readonly string InsertarArticulo =
        $"""
        INSERT INTO {ArticuloRequisicion.Tabla} ({ArticuloRequisicion.ColumnaRequisicionId.Nombre}, {ArticuloRequisicion.ColumnaClaveArticulo.Nombre},
            {ArticuloRequisicion.ColumnaCantidad.Nombre})
        VALUES (@{ArticuloRequisicion.ColumnaRequisicionId.Nombre}, @{ArticuloRequisicion.ColumnaClaveArticulo.Nombre},
            @{ArticuloRequisicion.ColumnaCantidad.Nombre})
        """;

    public async Task<List<RequisicionAlmacen>> ConsultarPendientesAsync(
        DbConnection conexion, Guid solicitanteUuid, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaSolicitanteUuid, solicitanteUuid);
        var pedidos = new Dictionary<long, RequisicionAlmacen>();
        await conexion.QueryAsync<RequisicionAlmacen, ArticuloRequisicion, long>(
            new CommandDefinition(Pendientes, parametros, cancellationToken: cancelacion),
            (pedido, articulo) =>
            {
                pedidos.TryAdd(pedido.Id, pedido);
                pedidos[pedido.Id].Articulos.Add(articulo);
                return pedido.Id;
            },
            splitOn: nameof(ArticuloRequisicion.ClaveArticulo));
        return [.. pedidos.Values];
    }

    public async Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaClave, requisicion.Clave);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaBorradorId, requisicion.BorradorId);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaSolicitanteUuid, requisicion.SolicitanteUuid);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaResponsable, requisicion.Responsable);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaRegistradaEn, requisicion.RegistradaEn);
        return await transaccion.Connection!.ExecuteScalarAsync<long>(
            new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task RechazarAsync(DbConnection conexion, long requisicionId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaId, requisicionId);
        await conexion.ExecuteAsync(new CommandDefinition(Rechazar, parametros, cancellationToken: cancelacion));
    }

    public async Task ConfirmarAsync(
        DbConnection conexion, long requisicionId, SolicitudRecibida recibida, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaId, requisicionId);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaIdAlmacen, recibida.Id);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaFolioAlmacen, recibida.Folio);
        await conexion.ExecuteAsync(new CommandDefinition(Confirmar, parametros, cancellationToken: cancelacion));
    }

    public async Task InsertarArticulosAsync(
        DbTransaction transaccion, long requisicionId, List<ArticuloRequisicion> articulos, CancellationToken cancelacion)
    {
        foreach (var articulo in articulos)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, ArticuloRequisicion.ColumnaRequisicionId, requisicionId);
            AgregarParametro(parametros, ArticuloRequisicion.ColumnaClaveArticulo, articulo.ClaveArticulo);
            AgregarParametro(parametros, ArticuloRequisicion.ColumnaCantidad, articulo.Cantidad);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarArticulo, parametros, transaccion, cancellationToken: cancelacion));
        }
    }
}
