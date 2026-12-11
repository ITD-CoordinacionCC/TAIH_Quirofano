using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class RequisicionesRepository : Repository<RequisicionAlmacen>, IRequisicionesRepository
{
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
}
