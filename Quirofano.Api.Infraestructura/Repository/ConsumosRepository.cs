using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class ConsumosRepository : Repository<ConsumoCirugia>, IConsumosRepository
{
    private static readonly string ConsultaConsumos =
        $"""
        SELECT {ConsumoCirugia.ColumnaClave.Nombre} AS {nameof(ConsumoCirugia.Clave)},
               {ConsumoCirugia.ColumnaTipo.Nombre} AS {nameof(ConsumoCirugia.Tipo)},
               {ConsumoCirugia.ColumnaClaveArticulo.Nombre} AS {nameof(ConsumoCirugia.ClaveArticulo)},
               {ConsumoCirugia.ColumnaDescripcion.Nombre} AS {nameof(ConsumoCirugia.Descripcion)},
               {ConsumoCirugia.ColumnaCantidad.Nombre} AS {nameof(ConsumoCirugia.Cantidad)},
               {ConsumoCirugia.ColumnaFolioEntrega.Nombre} AS {nameof(ConsumoCirugia.FolioEntrega)},
               {ConsumoCirugia.ColumnaUnidadUid.Nombre} AS {nameof(ConsumoCirugia.UnidadUid)},
               {ConsumoCirugia.ColumnaFolioAlmacen.Nombre} AS {nameof(ConsumoCirugia.FolioAlmacen)},
               {ConsumoCirugia.ColumnaCirculanteUuid.Nombre} AS {nameof(ConsumoCirugia.CirculanteUuid)},
               {ConsumoCirugia.ColumnaResponsable.Nombre} AS {nameof(ConsumoCirugia.Responsable)},
               {ConsumoCirugia.ColumnaRegistradoEn.Nombre} AS {nameof(ConsumoCirugia.RegistradoEn)}
        FROM {ConsumoCirugia.Tabla}
        WHERE {ConsumoCirugia.ColumnaCirugiaId.Nombre} = @{ConsumoCirugia.ColumnaCirugiaId.Nombre}
        ORDER BY {ConsumoCirugia.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaUnidad =
        $"""
        SELECT EXISTS (SELECT 1 FROM {ConsumoCirugia.Tabla}
                       WHERE {ConsumoCirugia.ColumnaUnidadUid.Nombre} = @{ConsumoCirugia.ColumnaUnidadUid.Nombre})
        """;

    /// <summary>ON CONFLICT: una unidad de sangre ya registrada no guarda nada.</summary>
    private static readonly string Insertar =
        $"""
        INSERT INTO {ConsumoCirugia.Tabla} ({ConsumoCirugia.ColumnaClave.Nombre}, {ConsumoCirugia.ColumnaCirugiaId.Nombre},
            {ConsumoCirugia.ColumnaTipo.Nombre}, {ConsumoCirugia.ColumnaClaveArticulo.Nombre}, {ConsumoCirugia.ColumnaDescripcion.Nombre},
            {ConsumoCirugia.ColumnaCantidad.Nombre}, {ConsumoCirugia.ColumnaFolioEntrega.Nombre}, {ConsumoCirugia.ColumnaUnidadUid.Nombre},
            {ConsumoCirugia.ColumnaFolioAlmacen.Nombre}, {ConsumoCirugia.ColumnaCirculanteUuid.Nombre},
            {ConsumoCirugia.ColumnaResponsable.Nombre}, {ConsumoCirugia.ColumnaRegistradoEn.Nombre})
        VALUES (@{ConsumoCirugia.ColumnaClave.Nombre}, @{ConsumoCirugia.ColumnaCirugiaId.Nombre},
            @{ConsumoCirugia.ColumnaTipo.Nombre}, @{ConsumoCirugia.ColumnaClaveArticulo.Nombre}, @{ConsumoCirugia.ColumnaDescripcion.Nombre},
            @{ConsumoCirugia.ColumnaCantidad.Nombre}, @{ConsumoCirugia.ColumnaFolioEntrega.Nombre}, @{ConsumoCirugia.ColumnaUnidadUid.Nombre},
            @{ConsumoCirugia.ColumnaFolioAlmacen.Nombre}, @{ConsumoCirugia.ColumnaCirculanteUuid.Nombre},
            @{ConsumoCirugia.ColumnaResponsable.Nombre}, @{ConsumoCirugia.ColumnaRegistradoEn.Nombre})
        ON CONFLICT ({ConsumoCirugia.ColumnaUnidadUid.Nombre}) DO NOTHING
        """;

    public async Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaConPaciente>(
            new CommandDefinition(ConsultasCirugia.ConPaciente, parametros, cancellationToken: cancelacion));
    }

    public async Task<List<ConsumoCirugia>> ConsultarAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, ConsumoCirugia.ColumnaCirugiaId, cirugiaId);
        var registrados = await conexion.QueryAsync<ConsumoCirugia>(new CommandDefinition(ConsultaConsumos, parametros, cancellationToken: cancelacion));
        return registrados.ToList();
    }

    public async Task<bool> UnidadRegistradaAsync(DbConnection conexion, Guid unidadUid, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, ConsumoCirugia.ColumnaUnidadUid, unidadUid);
        return await conexion.ExecuteScalarAsync<bool>(new CommandDefinition(ConsultaUnidad, parametros, cancellationToken: cancelacion));
    }

    public async Task<bool> InsertarAsync(DbConnection conexion, ConsumoCirugia consumo, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, ConsumoCirugia.ColumnaClave, consumo.Clave);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaCirugiaId, consumo.CirugiaId);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaTipo, consumo.Tipo);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaClaveArticulo, consumo.ClaveArticulo);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaDescripcion, consumo.Descripcion);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaCantidad, consumo.Cantidad);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaFolioEntrega, consumo.FolioEntrega);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaUnidadUid, consumo.UnidadUid);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaFolioAlmacen, consumo.FolioAlmacen);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaCirculanteUuid, consumo.CirculanteUuid);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaResponsable, consumo.Responsable);
        AgregarParametro(parametros, ConsumoCirugia.ColumnaRegistradoEn, consumo.RegistradoEn);
        return await conexion.ExecuteAsync(new CommandDefinition(Insertar, parametros, cancellationToken: cancelacion)) == 1;
    }
}
