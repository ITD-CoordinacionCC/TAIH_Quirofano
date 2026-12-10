using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class NotaPostoperatoriaRepository : Repository<NotaPostoperatoriaRegistrada>, INotaPostoperatoriaRepository
{
    private static readonly string ConsultaNota =
        $"""
        SELECT {NotaPostoperatoriaRegistrada.ColumnaId.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.Id)},
               {NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.CirugiaId)},
               {NotaPostoperatoriaRegistrada.ColumnaProcedimientoRealizado.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.ProcedimientoRealizado)},
               {NotaPostoperatoriaRegistrada.ColumnaHallazgos.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.Hallazgos)},
               {NotaPostoperatoriaRegistrada.ColumnaSangradoMl.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.SangradoMl)},
               {NotaPostoperatoriaRegistrada.ColumnaComplicaciones.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.Complicaciones)},
               {NotaPostoperatoriaRegistrada.ColumnaCirujanoUuid.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.CirujanoUuid)},
               {NotaPostoperatoriaRegistrada.ColumnaFolioDocumento.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.FolioDocumento)},
               {NotaPostoperatoriaRegistrada.ColumnaResponsable.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.Responsable)},
               {NotaPostoperatoriaRegistrada.ColumnaRegistradaEn.Nombre} AS {nameof(NotaPostoperatoriaRegistrada.RegistradaEn)}
        FROM {NotaPostoperatoriaRegistrada.Tabla}
        WHERE {NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre} = @{NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre}
        """;

    private static readonly string ConsultaPiezas =
        $"""
        SELECT {PiezaPatologia.ColumnaDescripcion.Nombre} AS {nameof(PiezaPatologia.Descripcion)}
        FROM {PiezaPatologia.Tabla}
        WHERE {PiezaPatologia.ColumnaNotaId.Nombre} = @{PiezaPatologia.ColumnaNotaId.Nombre}
        ORDER BY {PiezaPatologia.ColumnaId.Nombre}
        """;

    /// <summary>La restricción única de cirugia_id deja una sola nota por cirugía (QX-09.3).</summary>
    private static readonly string InsertarNota =
        $"""
        INSERT INTO {NotaPostoperatoriaRegistrada.Tabla} ({NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre},
            {NotaPostoperatoriaRegistrada.ColumnaProcedimientoRealizado.Nombre}, {NotaPostoperatoriaRegistrada.ColumnaHallazgos.Nombre},
            {NotaPostoperatoriaRegistrada.ColumnaSangradoMl.Nombre}, {NotaPostoperatoriaRegistrada.ColumnaComplicaciones.Nombre},
            {NotaPostoperatoriaRegistrada.ColumnaCirujanoUuid.Nombre}, {NotaPostoperatoriaRegistrada.ColumnaFolioDocumento.Nombre},
            {NotaPostoperatoriaRegistrada.ColumnaResponsable.Nombre}, {NotaPostoperatoriaRegistrada.ColumnaRegistradaEn.Nombre})
        VALUES (@{NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre},
            @{NotaPostoperatoriaRegistrada.ColumnaProcedimientoRealizado.Nombre}, @{NotaPostoperatoriaRegistrada.ColumnaHallazgos.Nombre},
            @{NotaPostoperatoriaRegistrada.ColumnaSangradoMl.Nombre}, @{NotaPostoperatoriaRegistrada.ColumnaComplicaciones.Nombre},
            @{NotaPostoperatoriaRegistrada.ColumnaCirujanoUuid.Nombre}, @{NotaPostoperatoriaRegistrada.ColumnaFolioDocumento.Nombre},
            @{NotaPostoperatoriaRegistrada.ColumnaResponsable.Nombre}, @{NotaPostoperatoriaRegistrada.ColumnaRegistradaEn.Nombre})
        ON CONFLICT ({NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre}) DO NOTHING
        RETURNING {NotaPostoperatoriaRegistrada.ColumnaId.Nombre}
        """;

    private static readonly string InsertarPieza =
        $"""
        INSERT INTO {PiezaPatologia.Tabla} ({PiezaPatologia.ColumnaNotaId.Nombre}, {PiezaPatologia.ColumnaDescripcion.Nombre})
        VALUES (@{PiezaPatologia.ColumnaNotaId.Nombre}, @{PiezaPatologia.ColumnaDescripcion.Nombre})
        """;

    public async Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaConPaciente>(
            new CommandDefinition(ConsultasCirugia.ConPaciente, parametros, cancellationToken: cancelacion));
    }

    public async Task<(NotaPostoperatoriaRegistrada Nota, List<PiezaPatologia> Piezas)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaCirugiaId, cirugiaId);
        var nota = await conexion.QuerySingleOrDefaultAsync<NotaPostoperatoriaRegistrada>(
            new CommandDefinition(ConsultaNota, parametros, cancellationToken: cancelacion));
        if (nota is null)
        {
            return null;
        }

        var deLaNota = new DynamicParameters();
        AgregarParametro(deLaNota, PiezaPatologia.ColumnaNotaId, nota.Id);
        var piezas = await conexion.QueryAsync<PiezaPatologia>(new CommandDefinition(ConsultaPiezas, deLaNota, cancellationToken: cancelacion));
        return (nota, piezas.ToList());
    }

    public async Task<long?> InsertarAsync(DbTransaction transaccion, NotaPostoperatoriaRegistrada nota, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaCirugiaId, nota.CirugiaId);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaProcedimientoRealizado, nota.ProcedimientoRealizado);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaHallazgos, nota.Hallazgos);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaSangradoMl, nota.SangradoMl);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaComplicaciones, nota.Complicaciones);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaCirujanoUuid, nota.CirujanoUuid);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaFolioDocumento, nota.FolioDocumento);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaResponsable, nota.Responsable);
        AgregarParametro(parametros, NotaPostoperatoriaRegistrada.ColumnaRegistradaEn, nota.RegistradaEn);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(InsertarNota, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task InsertarPiezasAsync(DbTransaction transaccion, long notaId, List<PiezaPatologia> piezas, CancellationToken cancelacion)
    {
        foreach (var pieza in piezas)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, PiezaPatologia.ColumnaNotaId, notaId);
            AgregarParametro(parametros, PiezaPatologia.ColumnaDescripcion, pieza.Descripcion);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarPieza, parametros, transaccion, cancellationToken: cancelacion));
        }
    }
}
