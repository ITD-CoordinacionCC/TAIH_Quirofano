using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class RequisicionesRepository : Repository<RequisicionAlmacen>, IRequisicionesRepository
{
    private const string Ids = "ids";
    private const string Limite = "limite";

    private static readonly string Insertar =
        $"""
        INSERT INTO {RequisicionAlmacen.Tabla} ({RequisicionAlmacen.ColumnaClave.Nombre}, {RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre},
            {RequisicionAlmacen.ColumnaFolioAlmacen.Nombre}, {RequisicionAlmacen.ColumnaEstadoAlmacen.Nombre},
            {RequisicionAlmacen.ColumnaResponsable.Nombre}, {RequisicionAlmacen.ColumnaRegistradaEn.Nombre})
        VALUES (@{RequisicionAlmacen.ColumnaClave.Nombre}, @{RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre},
            @{RequisicionAlmacen.ColumnaFolioAlmacen.Nombre}, @{RequisicionAlmacen.ColumnaEstadoAlmacen.Nombre},
            @{RequisicionAlmacen.ColumnaResponsable.Nombre}, @{RequisicionAlmacen.ColumnaRegistradaEn.Nombre})
        RETURNING {RequisicionAlmacen.ColumnaId.Nombre}
        """;

    private static readonly string InsertarArticulo =
        $"""
        INSERT INTO {ArticuloRequisicion.Tabla} ({ArticuloRequisicion.ColumnaRequisicionId.Nombre}, {ArticuloRequisicion.ColumnaClaveArticulo.Nombre},
            {ArticuloRequisicion.ColumnaCantidad.Nombre}, {ArticuloRequisicion.ColumnaUnidad.Nombre})
        VALUES (@{ArticuloRequisicion.ColumnaRequisicionId.Nombre}, @{ArticuloRequisicion.ColumnaClaveArticulo.Nombre},
            @{ArticuloRequisicion.ColumnaCantidad.Nombre}, @{ArticuloRequisicion.ColumnaUnidad.Nombre})
        """;

    private static readonly string ConsultaRecientes =
        $"""
        SELECT {RequisicionAlmacen.ColumnaId.Nombre} AS {nameof(RequisicionAlmacen.Id)},
               {RequisicionAlmacen.ColumnaClave.Nombre} AS {nameof(RequisicionAlmacen.Clave)},
               {RequisicionAlmacen.ColumnaSolicitanteUuid.Nombre} AS {nameof(RequisicionAlmacen.SolicitanteUuid)},
               {RequisicionAlmacen.ColumnaFolioAlmacen.Nombre} AS {nameof(RequisicionAlmacen.FolioAlmacen)},
               {RequisicionAlmacen.ColumnaEstadoAlmacen.Nombre} AS {nameof(RequisicionAlmacen.EstadoAlmacen)},
               {RequisicionAlmacen.ColumnaResponsable.Nombre} AS {nameof(RequisicionAlmacen.Responsable)},
               {RequisicionAlmacen.ColumnaRegistradaEn.Nombre} AS {nameof(RequisicionAlmacen.RegistradaEn)}
        FROM {RequisicionAlmacen.Tabla}
        ORDER BY {RequisicionAlmacen.ColumnaRegistradaEn.Nombre} DESC, {RequisicionAlmacen.ColumnaId.Nombre} DESC
        LIMIT @{Limite}
        """;

    private static readonly string ConsultaArticulos =
        $"""
        SELECT {ArticuloRequisicion.ColumnaRequisicionId.Nombre} AS {nameof(ArticuloRequisicion.RequisicionId)},
               {ArticuloRequisicion.ColumnaClaveArticulo.Nombre} AS {nameof(ArticuloRequisicion.ClaveArticulo)},
               {ArticuloRequisicion.ColumnaCantidad.Nombre} AS {nameof(ArticuloRequisicion.Cantidad)},
               {ArticuloRequisicion.ColumnaUnidad.Nombre} AS {nameof(ArticuloRequisicion.Unidad)}
        FROM {ArticuloRequisicion.Tabla}
        WHERE {ArticuloRequisicion.ColumnaRequisicionId.Nombre} = ANY(@{Ids})
        ORDER BY {ArticuloRequisicion.ColumnaId.Nombre}
        """;

    public async Task<long> InsertarAsync(DbTransaction transaccion, RequisicionAlmacen requisicion, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaClave, requisicion.Clave);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaSolicitanteUuid, requisicion.SolicitanteUuid);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaFolioAlmacen, requisicion.FolioAlmacen);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaEstadoAlmacen, requisicion.EstadoAlmacen);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaResponsable, requisicion.Responsable);
        AgregarParametro(parametros, RequisicionAlmacen.ColumnaRegistradaEn, requisicion.RegistradaEn);
        return await transaccion.Connection!.ExecuteScalarAsync<long>(
            new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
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
            AgregarParametro(parametros, ArticuloRequisicion.ColumnaUnidad, articulo.Unidad);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarArticulo, parametros, transaccion, cancellationToken: cancelacion));
        }
    }

    public async Task<List<RequisicionAlmacen>> ConsultarRecientesAsync(DbConnection conexion, CancellationToken cancelacion)
    {
        var limite = new DynamicParameters();
        AgregarParametro(limite, ArticuloRequisicion.ColumnaCantidad with { Nombre = Limite }, Requisiciones.Recientes);
        var requisiciones = (await conexion.QueryAsync<RequisicionAlmacen>(
            new CommandDefinition(ConsultaRecientes, limite, cancellationToken: cancelacion))).ToList();

        var ids = new DynamicParameters();
        ids.Add(Ids, requisiciones.ConvertAll(r => r.Id));
        var articulos = (await conexion.QueryAsync<ArticuloRequisicion>(
            new CommandDefinition(ConsultaArticulos, ids, cancellationToken: cancelacion))).ToLookup(a => a.RequisicionId);
        requisiciones.ForEach(r => r.Articulos.AddRange(articulos[r.Id]));
        return requisiciones;
    }
}
