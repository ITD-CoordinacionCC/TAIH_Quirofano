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
