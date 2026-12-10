using System.Data.Common;
using Dapper;
using Npgsql;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class ProgramacionCirugiaRepository : Repository<MovimientoCirugia>, IProgramacionCirugiaRepository
{
    private static readonly string Consulta =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaProgramada.Id)},
               c.{Cirugia.ColumnaSolicitudId.Nombre} AS {nameof(CirugiaProgramada.SolicitudId)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaProgramada.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaProgramada.Estado)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(CirugiaProgramada.ClaveSala)},
               c.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(CirugiaProgramada.InicioProgramado)},
               c.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(CirugiaProgramada.FinProgramado)},
               c.{Cirugia.ColumnaMotivoCancelacion.Nombre} AS {nameof(CirugiaProgramada.MotivoCancelacion)},
               m.{MovimientoCirugia.ColumnaTipo.Nombre} AS {nameof(CirugiaProgramada.TipoMovimiento)},
               m.{MovimientoCirugia.ColumnaMotivo.Nombre} AS {nameof(CirugiaProgramada.MotivoMovimiento)},
               m.{MovimientoCirugia.ColumnaFecha.Nombre} AS {nameof(CirugiaProgramada.FechaMovimiento)}
        FROM {Cirugia.Tabla} c
        JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        LEFT JOIN LATERAL (
            SELECT {MovimientoCirugia.ColumnaTipo.Nombre}, {MovimientoCirugia.ColumnaMotivo.Nombre}, {MovimientoCirugia.ColumnaFecha.Nombre}
            FROM {MovimientoCirugia.Tabla}
            WHERE {MovimientoCirugia.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
            ORDER BY {MovimientoCirugia.ColumnaId.Nombre} DESC
            LIMIT 1
        ) m ON true
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    /// <summary>
    /// La reserva de la cirugía (con la clave de la cirugía) y cada pedido urgente (con su propia
    /// clave), en el orden en que se pidieron.
    /// </summary>
    private static readonly string ConsultaFoliosSangre =
        $"""
        SELECT {Cirugia.ColumnaFolioBancoSangre.Nombre} AS {nameof(FolioSangre.Folio)}, {Cirugia.ColumnaClave.Nombre} AS {nameof(FolioSangre.Uid)}, 0 AS orden
        FROM {Cirugia.Tabla}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre} AND {Cirugia.ColumnaFolioBancoSangre.Nombre} IS NOT NULL
        UNION ALL
        SELECT {PedidoSangreAdicional.ColumnaFolioBancoSangre.Nombre}, {PedidoSangreAdicional.ColumnaClave.Nombre}, {PedidoSangreAdicional.ColumnaId.Nombre}
        FROM {PedidoSangreAdicional.Tabla}
        WHERE {PedidoSangreAdicional.ColumnaCirugiaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        ORDER BY orden
        """;

    /// <summary>Bloquea solo la fila de la cirugía hasta el final de la transacción.</summary>
    private static readonly string ConsultaBloqueada = Consulta + $"\nFOR UPDATE OF c";

    /// <summary>
    /// La restricción de exclusión de la sala rechaza el empalme con otra cirugía activa (QX-04.1).
    /// Tras ese error la transacción queda abortada; el handler responde sin hacer nada más.
    /// </summary>
    private static readonly string Reprogramar =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaSalaId.Nombre} = @{Cirugia.ColumnaSalaId.Nombre},
            {Cirugia.ColumnaInicioProgramado.Nombre} = @{Cirugia.ColumnaInicioProgramado.Nombre},
            {Cirugia.ColumnaFinProgramado.Nombre} = @{Cirugia.ColumnaFinProgramado.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    private static readonly string CambiarEstado =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaEstado.Nombre} = @{Cirugia.ColumnaEstado.Nombre},
            {Cirugia.ColumnaMotivoCancelacion.Nombre} = @{Cirugia.ColumnaMotivoCancelacion.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    private static readonly string CancelarSolicitud =
        $"""
        UPDATE {SolicitudCirugia.Tabla}
        SET {SolicitudCirugia.ColumnaEstado.Nombre} = @{SolicitudCirugia.ColumnaEstado.Nombre}
        WHERE {SolicitudCirugia.ColumnaId.Nombre} = @{SolicitudCirugia.ColumnaId.Nombre}
        """;

    private static readonly string InsertarMovimiento =
        $"""
        INSERT INTO {MovimientoCirugia.Tabla} ({MovimientoCirugia.ColumnaCirugiaId.Nombre}, {MovimientoCirugia.ColumnaTipo.Nombre},
            {MovimientoCirugia.ColumnaMotivo.Nombre}, {MovimientoCirugia.ColumnaFecha.Nombre})
        VALUES (@{MovimientoCirugia.ColumnaCirugiaId.Nombre}, @{MovimientoCirugia.ColumnaTipo.Nombre},
            @{MovimientoCirugia.ColumnaMotivo.Nombre}, @{MovimientoCirugia.ColumnaFecha.Nombre})
        """;

    public async Task<CirugiaProgramada?> ObtenerAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaProgramada>(
            new CommandDefinition(transaccion is null ? Consulta : ConsultaBloqueada, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<List<FolioSangre>> ConsultarFoliosSangreAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        var folios = await conexion.QueryAsync<(string Folio, Guid Uid, long Orden)>(
            new CommandDefinition(ConsultaFoliosSangre, parametros, cancellationToken: cancelacion));
        return folios.Select(f => new FolioSangre(f.Folio, f.Uid)).ToList();
    }

    public async Task<bool> ReprogramarAsync(
        DbTransaction transaccion, long cirugiaId, long salaId, DateTime inicio, DateTime fin, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaSalaId, salaId);
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado, inicio);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado, fin);
        try
        {
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(Reprogramar, parametros, transaccion, cancellationToken: cancelacion));
            return true;
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ExclusionViolation)
        {
            return false;
        }
    }

    public async Task CambiarEstadoAsync(
        DbTransaction transaccion, long cirugiaId, string estado, string? motivoCancelacion, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaEstado, estado);
        AgregarParametro(parametros, Cirugia.ColumnaMotivoCancelacion, motivoCancelacion);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(CambiarEstado, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task CancelarSolicitudAsync(DbTransaction transaccion, long solicitudId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaId, solicitudId);
        AgregarParametro(parametros, SolicitudCirugia.ColumnaEstado, Domain.Constantes.Solicitudes.Cancelada);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(CancelarSolicitud, parametros, transaccion, cancellationToken: cancelacion));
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
