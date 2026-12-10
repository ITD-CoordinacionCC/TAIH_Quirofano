using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class VerificacionRepository : Repository<VerificacionPreoperatoria>, IVerificacionRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaParaVerificar.Id)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaParaVerificar.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaParaVerificar.Estado)},
               c.{Cirugia.ColumnaEncargadoVerificacion.Nombre} AS {nameof(CirugiaParaVerificar.Encargado)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaParaVerificar.PacienteUuid)},
               s.{SolicitudCirugia.ColumnaComponenteSangre.Nombre} AS {nameof(CirugiaParaVerificar.ComponenteSangre)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    /// <summary>Dentro de un command: bloquea la cirugía para que dos registros no avancen a la vez.</summary>
    private static readonly string ConsultaCirugiaBloqueada = ConsultaCirugia + "\nFOR UPDATE OF c";

    private static readonly string ActualizarEncargado =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaEncargadoVerificacion.Nombre} = @{Cirugia.ColumnaEncargadoVerificacion.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaUltima =
        $"""
        SELECT {VerificacionPreoperatoria.ColumnaId.Nombre} AS {nameof(VerificacionPreoperatoria.Id)},
               {VerificacionPreoperatoria.ColumnaCirugiaId.Nombre} AS {nameof(VerificacionPreoperatoria.CirugiaId)},
               {VerificacionPreoperatoria.ColumnaResultado.Nombre} AS {nameof(VerificacionPreoperatoria.Resultado)},
               {VerificacionPreoperatoria.ColumnaMotivo.Nombre} AS {nameof(VerificacionPreoperatoria.Motivo)},
               {VerificacionPreoperatoria.ColumnaIdentidad.Nombre} AS {nameof(VerificacionPreoperatoria.Identidad)},
               {VerificacionPreoperatoria.ColumnaResumenClinico.Nombre} AS {nameof(VerificacionPreoperatoria.ResumenClinico)},
               {VerificacionPreoperatoria.ColumnaSangre.Nombre} AS {nameof(VerificacionPreoperatoria.Sangre)},
               {VerificacionPreoperatoria.ColumnaSangreDisponible.Nombre} AS {nameof(VerificacionPreoperatoria.SangreDisponible)},
               {VerificacionPreoperatoria.ColumnaResponsable.Nombre} AS {nameof(VerificacionPreoperatoria.Responsable)},
               {VerificacionPreoperatoria.ColumnaRegistradaEn.Nombre} AS {nameof(VerificacionPreoperatoria.RegistradaEn)}
        FROM {VerificacionPreoperatoria.Tabla}
        WHERE {VerificacionPreoperatoria.ColumnaCirugiaId.Nombre} = @{VerificacionPreoperatoria.ColumnaCirugiaId.Nombre}
        ORDER BY {VerificacionPreoperatoria.ColumnaId.Nombre} DESC
        LIMIT 1
        """;

    private static readonly string ConsultaPuntos =
        $"""
        SELECT {PuntoVerificacion.ColumnaPunto.Nombre} AS {nameof(PuntoVerificacion.Punto)},
               {PuntoVerificacion.ColumnaCumplido.Nombre} AS {nameof(PuntoVerificacion.Cumplido)}
        FROM {PuntoVerificacion.Tabla}
        WHERE {PuntoVerificacion.ColumnaVerificacionId.Nombre} = @{PuntoVerificacion.ColumnaVerificacionId.Nombre}
        ORDER BY {PuntoVerificacion.ColumnaId.Nombre}
        """;

    private static readonly string InsertarVerificacion =
        $"""
        INSERT INTO {VerificacionPreoperatoria.Tabla} ({VerificacionPreoperatoria.ColumnaCirugiaId.Nombre},
            {VerificacionPreoperatoria.ColumnaResultado.Nombre}, {VerificacionPreoperatoria.ColumnaMotivo.Nombre},
            {VerificacionPreoperatoria.ColumnaIdentidad.Nombre}, {VerificacionPreoperatoria.ColumnaResumenClinico.Nombre},
            {VerificacionPreoperatoria.ColumnaSangre.Nombre}, {VerificacionPreoperatoria.ColumnaSangreDisponible.Nombre},
            {VerificacionPreoperatoria.ColumnaResponsable.Nombre}, {VerificacionPreoperatoria.ColumnaRegistradaEn.Nombre})
        VALUES (@{VerificacionPreoperatoria.ColumnaCirugiaId.Nombre},
            @{VerificacionPreoperatoria.ColumnaResultado.Nombre}, @{VerificacionPreoperatoria.ColumnaMotivo.Nombre},
            @{VerificacionPreoperatoria.ColumnaIdentidad.Nombre}, @{VerificacionPreoperatoria.ColumnaResumenClinico.Nombre},
            @{VerificacionPreoperatoria.ColumnaSangre.Nombre}, @{VerificacionPreoperatoria.ColumnaSangreDisponible.Nombre},
            @{VerificacionPreoperatoria.ColumnaResponsable.Nombre}, @{VerificacionPreoperatoria.ColumnaRegistradaEn.Nombre})
        RETURNING {VerificacionPreoperatoria.ColumnaId.Nombre}
        """;

    private static readonly string InsertarPunto =
        $"""
        INSERT INTO {PuntoVerificacion.Tabla} ({PuntoVerificacion.ColumnaVerificacionId.Nombre}, {PuntoVerificacion.ColumnaPunto.Nombre},
            {PuntoVerificacion.ColumnaCumplido.Nombre})
        VALUES (@{PuntoVerificacion.ColumnaVerificacionId.Nombre}, @{PuntoVerificacion.ColumnaPunto.Nombre},
            @{PuntoVerificacion.ColumnaCumplido.Nombre})
        """;

    private static readonly string ActualizarEstado =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaEstado.Nombre} = @{Cirugia.ColumnaEstado.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    private static readonly string InsertarMovimiento =
        $"""
        INSERT INTO {MovimientoCirugia.Tabla} ({MovimientoCirugia.ColumnaCirugiaId.Nombre}, {MovimientoCirugia.ColumnaTipo.Nombre},
            {MovimientoCirugia.ColumnaMotivo.Nombre}, {MovimientoCirugia.ColumnaFecha.Nombre})
        VALUES (@{MovimientoCirugia.ColumnaCirugiaId.Nombre}, @{MovimientoCirugia.ColumnaTipo.Nombre},
            @{MovimientoCirugia.ColumnaMotivo.Nombre}, @{MovimientoCirugia.ColumnaFecha.Nombre})
        """;

    public async Task<CirugiaParaVerificar?> ObtenerCirugiaAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        var sql = transaccion is null ? ConsultaCirugia : ConsultaCirugiaBloqueada;
        return await conexion.QuerySingleOrDefaultAsync<CirugiaParaVerificar>(
            new CommandDefinition(sql, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task AsignarEncargadoAsync(DbTransaction transaccion, long cirugiaId, string encargado, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaEncargadoVerificacion, encargado);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(ActualizarEncargado, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<(VerificacionPreoperatoria Verificacion, List<PuntoVerificacion> Puntos)?> ObtenerUltimaAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaCirugiaId, cirugiaId);
        var verificacion = await conexion.QuerySingleOrDefaultAsync<VerificacionPreoperatoria>(
            new CommandDefinition(ConsultaUltima, parametros, cancellationToken: cancelacion));
        if (verificacion is null)
        {
            return null;
        }

        var deLaVerificacion = new DynamicParameters();
        AgregarParametro(deLaVerificacion, PuntoVerificacion.ColumnaVerificacionId, verificacion.Id);
        var puntos = await conexion.QueryAsync<PuntoVerificacion>(
            new CommandDefinition(ConsultaPuntos, deLaVerificacion, cancellationToken: cancelacion));
        return (verificacion, puntos.ToList());
    }

    public async Task RegistrarAsync(
        DbTransaction transaccion, VerificacionPreoperatoria verificacion, List<PuntoVerificacion> puntos, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaCirugiaId, verificacion.CirugiaId);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaResultado, verificacion.Resultado);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaMotivo, verificacion.Motivo);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaIdentidad, verificacion.Identidad);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaResumenClinico, verificacion.ResumenClinico);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaSangre, verificacion.Sangre);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaSangreDisponible, verificacion.SangreDisponible);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaResponsable, verificacion.Responsable);
        AgregarParametro(parametros, VerificacionPreoperatoria.ColumnaRegistradaEn, verificacion.RegistradaEn);
        var id = await transaccion.Connection!.QuerySingleAsync<long>(
            new CommandDefinition(InsertarVerificacion, parametros, transaccion, cancellationToken: cancelacion));
        foreach (var punto in puntos)
        {
            var delPunto = new DynamicParameters();
            AgregarParametro(delPunto, PuntoVerificacion.ColumnaVerificacionId, id);
            AgregarParametro(delPunto, PuntoVerificacion.ColumnaPunto, punto.Punto);
            AgregarParametro(delPunto, PuntoVerificacion.ColumnaCumplido, punto.Cumplido);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarPunto, delPunto, transaccion, cancellationToken: cancelacion));
        }
    }

    public async Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaEstado, estado);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(ActualizarEstado, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task RegistrarMovimientoAsync(DbTransaction transaccion, MovimientoCirugia movimiento, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, MovimientoCirugia.ColumnaCirugiaId, movimiento.CirugiaId);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaTipo, movimiento.Tipo);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaMotivo, movimiento.Motivo);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaFecha, movimiento.Fecha);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarMovimiento, parametros, transaccion, cancellationToken: cancelacion));
    }
}
