using System.Data;
using System.Data.Common;
using Dapper;
using Npgsql;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class CirugiasRepository : Repository<Cirugia>, ICirugiasRepository
{
    private const string ParametroPrefijo = "prefijo";
    private const string ParametroSolicitudId = "solicitud_programada_id";
    private const string ParametroDesde = "desde";
    private const string ParametroCirugias = "cirugias";

    private static readonly string EstadosActivos =
        $"('{EstadosCirugia.Programada}', '{EstadosCirugia.EnPreparacion}', '{EstadosCirugia.EnCurso}')";

    /// <summary>FOR UPDATE OF c: nadie mueve ni programa en la sala mientras se hace lugar a la emergencia.</summary>
    private static readonly string ConsultaAgenda =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaEnAgenda.Id)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaEnAgenda.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaEnAgenda.Estado)},
               c.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(CirugiaEnAgenda.InicioProgramado)},
               c.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(CirugiaEnAgenda.FinProgramado)},
               s.{SolicitudCirugia.ColumnaTipoCirugia.Nombre} AS {nameof(CirugiaEnAgenda.TipoCirugia)},
               s.{SolicitudCirugia.ColumnaEdadPaciente.Nombre} AS {nameof(CirugiaEnAgenda.EdadPaciente)},
               s.{SolicitudCirugia.ColumnaPacienteEmbarazada.Nombre} AS {nameof(CirugiaEnAgenda.PacienteEmbarazada)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        WHERE c.{Cirugia.ColumnaSalaId.Nombre} = @{Cirugia.ColumnaSalaId.Nombre}
          AND c.{Cirugia.ColumnaFinProgramado.Nombre} > @{ParametroDesde}
          AND c.{Cirugia.ColumnaEstado.Nombre} IN {EstadosActivos}
        ORDER BY c.{Cirugia.ColumnaInicioProgramado.Nombre}, c.{Cirugia.ColumnaId.Nombre}
        FOR UPDATE OF c
        """;

    private static readonly string ConsultaSalaLibre =
        $"""
        SELECT s.{Sala.ColumnaId.Nombre} AS {nameof(SalaDestino.Id)}, s.{Sala.ColumnaClaveSala.Nombre} AS {nameof(SalaDestino.ClaveSala)}
        FROM {Sala.Tabla} s
        WHERE s.{Sala.ColumnaEstado.Nombre} = '{EstadosSala.Disponible}'
          AND NOT EXISTS (
              SELECT 1 FROM {Cirugia.Tabla} c
              WHERE c.{Cirugia.ColumnaSalaId.Nombre} = s.{Sala.ColumnaId.Nombre}
                AND c.{Cirugia.ColumnaEstado.Nombre} IN {EstadosActivos}
                AND c.{Cirugia.ColumnaInicioProgramado.Nombre} < @{Cirugia.ColumnaFinProgramado.Nombre}
                AND c.{Cirugia.ColumnaFinProgramado.Nombre} > @{Cirugia.ColumnaInicioProgramado.Nombre})
        ORDER BY s.{Sala.ColumnaClaveSala.Nombre}
        LIMIT 1
        """;

    private static readonly string ConsultaCompromisos =
        $"""
        SELECT DISTINCT propio.{EquipoQuirurgico.ColumnaCirugiaId.Nombre} AS {nameof(CompromisoEquipo.CirugiaId)},
               otra.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(CompromisoEquipo.InicioProgramado)},
               otra.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(CompromisoEquipo.FinProgramado)}
        FROM {EquipoQuirurgico.Tabla} propio
        JOIN {EquipoQuirurgico.Tabla} ajeno
          ON ajeno.{EquipoQuirurgico.ColumnaPersonalUuid.Nombre} = propio.{EquipoQuirurgico.ColumnaPersonalUuid.Nombre}
        JOIN {Cirugia.Tabla} otra ON otra.{Cirugia.ColumnaId.Nombre} = ajeno.{EquipoQuirurgico.ColumnaCirugiaId.Nombre}
        WHERE propio.{EquipoQuirurgico.ColumnaCirugiaId.Nombre} = ANY(@{ParametroCirugias})
          AND otra.{Cirugia.ColumnaSalaId.Nombre} <> @{Cirugia.ColumnaSalaId.Nombre}
          AND otra.{Cirugia.ColumnaFinProgramado.Nombre} > @{ParametroDesde}
          AND otra.{Cirugia.ColumnaEstado.Nombre} IN {EstadosActivos}
        """;

    private static readonly string Retrasar =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaInicioProgramado.Nombre} = @{Cirugia.ColumnaInicioProgramado.Nombre},
            {Cirugia.ColumnaFinProgramado.Nombre} = @{Cirugia.ColumnaFinProgramado.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre};
        INSERT INTO {MovimientoCirugia.Tabla} ({MovimientoCirugia.ColumnaCirugiaId.Nombre}, {MovimientoCirugia.ColumnaTipo.Nombre},
            {MovimientoCirugia.ColumnaMotivo.Nombre}, {MovimientoCirugia.ColumnaFecha.Nombre})
        VALUES (@{Cirugia.ColumnaId.Nombre}, @{MovimientoCirugia.ColumnaTipo.Nombre},
            @{MovimientoCirugia.ColumnaMotivo.Nombre}, @{MovimientoCirugia.ColumnaFecha.Nombre})
        """;

    /// <summary>FOR UPDATE OF s: dos programaciones de la misma solicitud no avanzan a la vez (QX-03.4).</summary>
    private static readonly string ConsultaSolicitud =
        $"""
        SELECT s.{SolicitudCirugia.ColumnaId.Nombre} AS {nameof(SolicitudPorProgramar.Id)},
               s.{SolicitudCirugia.ColumnaClave.Nombre} AS {nameof(SolicitudPorProgramar.Clave)},
               s.{SolicitudCirugia.ColumnaFolio.Nombre} AS {nameof(SolicitudPorProgramar.Folio)},
               s.{SolicitudCirugia.ColumnaEstado.Nombre} AS {nameof(SolicitudPorProgramar.Estado)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(SolicitudPorProgramar.PacienteUuid)},
               s.{SolicitudCirugia.ColumnaTipoCirugia.Nombre} AS {nameof(SolicitudPorProgramar.TipoCirugia)},
               s.{SolicitudCirugia.ColumnaRequiereSangre.Nombre} AS {nameof(SolicitudPorProgramar.RequiereSangre)},
               s.{SolicitudCirugia.ColumnaComponenteSangre.Nombre} AS {nameof(SolicitudPorProgramar.ComponenteSangre)},
               s.{SolicitudCirugia.ColumnaUnidadesSangre.Nombre} AS {nameof(SolicitudPorProgramar.UnidadesSangre)},
               s.{SolicitudCirugia.ColumnaEdadPaciente.Nombre} AS {nameof(SolicitudPorProgramar.EdadPaciente)},
               s.{SolicitudCirugia.ColumnaPacienteEmbarazada.Nombre} AS {nameof(SolicitudPorProgramar.PacienteEmbarazada)},
               p.{Procedimiento.ColumnaDuracionMinutos.Nombre} AS {nameof(SolicitudPorProgramar.DuracionMinutos)}
        FROM {SolicitudCirugia.Tabla} s
        JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}
        WHERE s.{SolicitudCirugia.ColumnaFolio.Nombre} = @{SolicitudCirugia.ColumnaFolio.Nombre}
        FOR UPDATE OF s
        """;

    private static readonly string ConsultaSala =
        $"""
        SELECT {Sala.ColumnaId.Nombre}
        FROM {Sala.Tabla}
        WHERE {Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre}
        """;

    /// <summary>El folio sale de la secuencia con el año del inicio programado: QX-2026-000031.</summary>
    private static readonly string Insertar =
        $"""
        INSERT INTO {Cirugia.Tabla} ({Cirugia.ColumnaFolio.Nombre}, {Cirugia.ColumnaSalaId.Nombre},
            {Cirugia.ColumnaSolicitudId.Nombre}, {Cirugia.ColumnaEstado.Nombre},
            {Cirugia.ColumnaInicioProgramado.Nombre}, {Cirugia.ColumnaFinProgramado.Nombre})
        VALUES (@{ParametroPrefijo} || '-' || to_char(@{Cirugia.ColumnaInicioProgramado.Nombre}, 'YYYY') || '-'
                    || lpad(nextval('{Cirugia.SecuenciaFolio}')::text, 6, '0'),
                @{Cirugia.ColumnaSalaId.Nombre}, @{Cirugia.ColumnaSolicitudId.Nombre}, @{Cirugia.ColumnaEstado.Nombre},
                @{Cirugia.ColumnaInicioProgramado.Nombre}, @{Cirugia.ColumnaFinProgramado.Nombre})
        RETURNING {Cirugia.ColumnaId.Nombre} AS {nameof(Cirugia.Id)},
                  {Cirugia.ColumnaFolio.Nombre} AS {nameof(Cirugia.Folio)},
                  {Cirugia.ColumnaSalaId.Nombre} AS {nameof(Cirugia.SalaId)},
                  {Cirugia.ColumnaSolicitudId.Nombre} AS {nameof(Cirugia.SolicitudId)},
                  {Cirugia.ColumnaEstado.Nombre} AS {nameof(Cirugia.Estado)},
                  {Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(Cirugia.InicioProgramado)},
                  {Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(Cirugia.FinProgramado)}
        """;

    private static readonly string GuardarFolios =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaFolioBancoSangre.Nombre} = @{Cirugia.ColumnaFolioBancoSangre.Nombre},
            {Cirugia.ColumnaFolioReservaCama.Nombre} = @{Cirugia.ColumnaFolioReservaCama.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    private static readonly string MarcarProgramada =
        $"""
        UPDATE {SolicitudCirugia.Tabla}
        SET {SolicitudCirugia.ColumnaEstado.Nombre} = '{Solicitudes.Programada}'
        WHERE {SolicitudCirugia.ColumnaId.Nombre} = @{ParametroSolicitudId}
        """;

    public async Task<SolicitudPorProgramar?> ObtenerSolicitudAsync(
        DbTransaction transaccion, string folioSolicitud, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaFolio, folioSolicitud);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<SolicitudPorProgramar>(
            new CommandDefinition(ConsultaSolicitud, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<long?> ObtenerSalaIdAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaClaveSala, claveSala);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(ConsultaSala, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<Cirugia?> InsertarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        parametros.Add(ParametroPrefijo, EstadosCirugia.PrefijoFolio, DbType.String, size: EstadosCirugia.PrefijoFolio.Length);
        AgregarParametro(parametros, Cirugia.ColumnaSalaId, cirugia.SalaId);
        AgregarParametro(parametros, Cirugia.ColumnaSolicitudId, cirugia.SolicitudId);
        AgregarParametro(parametros, Cirugia.ColumnaEstado, cirugia.Estado);
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado, cirugia.InicioProgramado);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado, cirugia.FinProgramado);
        try
        {
            return await transaccion.Connection!.QuerySingleAsync<Cirugia>(
                new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ExclusionViolation)
        {
            return null;
        }
    }

    public async Task<List<CirugiaEnAgenda>> ConsultarAgendaSalaAsync(
        DbTransaction transaccion, long salaId, DateTime desde, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaSalaId, salaId);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado with { Nombre = ParametroDesde }, desde);
        return (await transaccion.Connection!.QueryAsync<CirugiaEnAgenda>(
            new CommandDefinition(ConsultaAgenda, parametros, transaccion, cancellationToken: cancelacion))).ToList();
    }

    public async Task<SalaDestino?> BuscarSalaLibreAsync(DbTransaction transaccion, Intervalo horario, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado, horario.Inicio);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado, horario.Fin);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<SalaDestino>(
            new CommandDefinition(ConsultaSalaLibre, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<List<CompromisoEquipo>> ConsultarCompromisosEquipoAsync(
        DbTransaction transaccion, long salaId, List<long> cirugiaIds, DateTime desde, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaSalaId, salaId);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado with { Nombre = ParametroDesde }, desde);
        parametros.Add(ParametroCirugias, cirugiaIds);
        return (await transaccion.Connection!.QueryAsync<CompromisoEquipo>(
            new CommandDefinition(ConsultaCompromisos, parametros, transaccion, cancellationToken: cancelacion))).ToList();
    }

    public async Task RetrasarAsync(DbTransaction transaccion, RetrasoCirugia retraso, DateTime fecha, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, retraso.CirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado, retraso.InicioProgramado);
        AgregarParametro(parametros, Cirugia.ColumnaFinProgramado, retraso.FinProgramado);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaTipo, MovimientosCirugia.Retraso);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaMotivo, MovimientosCirugia.MotivoRetraso);
        AgregarParametro(parametros, MovimientoCirugia.ColumnaFecha, fecha);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(Retrasar, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task ConfirmarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion)
    {
        var folios = new DynamicParameters();
        AgregarParametro(folios, Cirugia.ColumnaId, cirugia.Id);
        AgregarParametro(folios, Cirugia.ColumnaFolioBancoSangre, cirugia.FolioBancoSangre);
        AgregarParametro(folios, Cirugia.ColumnaFolioReservaCama, cirugia.FolioReservaCama);
        await transaccion.Connection!.ExecuteAsync(
            new CommandDefinition(GuardarFolios, folios, transaccion, cancellationToken: cancelacion));

        var solicitud = new DynamicParameters();
        solicitud.Add(ParametroSolicitudId, cirugia.SolicitudId, SolicitudCirugia.ColumnaId.Tipo);
        await transaccion.Connection!.ExecuteAsync(
            new CommandDefinition(MarcarProgramada, solicitud, transaccion, cancellationToken: cancelacion));
    }
}
