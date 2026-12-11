using System.Data;
using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class SolicitudesRepository : Repository<SolicitudCirugia>, ISolicitudesRepository
{
    private const string ParametroPrefijo = "prefijo";
    private const string ParametroSolicitudId = "solicitud_id_excluida";
    private const string ParametroEstados = "estados";
    private const string ParametroModulos = "modulos";
    private const string ParametroSolicitudes = "solicitudes";

    private static readonly string ConsultaProcedimiento =
        $"""
        SELECT {Procedimiento.ColumnaId.Nombre}
        FROM {Procedimiento.Tabla}
        WHERE {Procedimiento.ColumnaClaveProcedimiento.Nombre} = @{Procedimiento.ColumnaClaveProcedimiento.Nombre}
        """;

    private static readonly List<Columna> ColumnasInsertadas =
    [
        SolicitudCirugia.ColumnaModuloOrigen, SolicitudCirugia.ColumnaFolioReferencia, SolicitudCirugia.ColumnaClaveOrigen,
        SolicitudCirugia.ColumnaPacienteUuid, SolicitudCirugia.ColumnaMedicoSolicitanteUuid, SolicitudCirugia.ColumnaProcedimientoId,
        SolicitudCirugia.ColumnaDiagnostico, SolicitudCirugia.ColumnaCie10, SolicitudCirugia.ColumnaTipoCirugia,
        SolicitudCirugia.ColumnaEdadPaciente, SolicitudCirugia.ColumnaPacienteEmbarazada, SolicitudCirugia.ColumnaRequiereSangre,
        SolicitudCirugia.ColumnaComponenteSangre, SolicitudCirugia.ColumnaUnidadesSangre, SolicitudCirugia.ColumnaEstado,
        SolicitudCirugia.ColumnaFechaSolicitud,
    ];

    private static readonly string ColumnasClave =
        $"""
        {SolicitudCirugia.ColumnaId.Nombre} AS {nameof(SolicitudCirugia.Id)},
               {SolicitudCirugia.ColumnaFolio.Nombre} AS {nameof(SolicitudCirugia.Folio)},
               {SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(SolicitudCirugia.PacienteUuid)},
               {SolicitudCirugia.ColumnaEstado.Nombre} AS {nameof(SolicitudCirugia.Estado)},
               {SolicitudCirugia.ColumnaFechaSolicitud.Nombre} AS {nameof(SolicitudCirugia.FechaSolicitud)}
        """;

    /// <summary>
    /// El folio sale de la secuencia con el año de la fecha de la solicitud: QX-SOL-2026-000045.
    /// ON CONFLICT: un reenvío con el mismo módulo y claveOrigen no guarda nada (REC-005).
    /// </summary>
    private static readonly string Insertar =
        $"""
        INSERT INTO {SolicitudCirugia.Tabla} ({SolicitudCirugia.ColumnaFolio.Nombre}, {string.Join(", ", ColumnasInsertadas.Select(c => c.Nombre))})
        VALUES (@{ParametroPrefijo} || '-' || to_char(@{SolicitudCirugia.ColumnaFechaSolicitud.Nombre}, 'YYYY') || '-'
                    || lpad(nextval('{SolicitudCirugia.SecuenciaFolio}')::text, 6, '0'),
                {string.Join(", ", ColumnasInsertadas.Select(c => "@" + c.Nombre))})
        ON CONFLICT ({SolicitudCirugia.ColumnaModuloOrigen.Nombre}, {SolicitudCirugia.ColumnaClaveOrigen.Nombre}) DO NOTHING
        RETURNING {ColumnasClave}
        """;

    private static readonly string ConsultaPorOrigen =
        $"""
        SELECT {ColumnasClave}
        FROM {SolicitudCirugia.Tabla}
        WHERE {SolicitudCirugia.ColumnaModuloOrigen.Nombre} = @{SolicitudCirugia.ColumnaModuloOrigen.Nombre}
          AND {SolicitudCirugia.ColumnaClaveOrigen.Nombre} = @{SolicitudCirugia.ColumnaClaveOrigen.Nombre}
        """;

    private static readonly string InsertarSangre =
        $"""
        INSERT INTO {SangreEstabilizacion.Tabla} ({SangreEstabilizacion.ColumnaSolicitudId.Nombre},
            {SangreEstabilizacion.ColumnaFolioBancoSangre.Nombre}, {SangreEstabilizacion.ColumnaComponente.Nombre},
            {SangreEstabilizacion.ColumnaSolicitadas.Nombre}, {SangreEstabilizacion.ColumnaEntregadas.Nombre},
            {SangreEstabilizacion.ColumnaPendientes.Nombre})
        VALUES (@{SangreEstabilizacion.ColumnaSolicitudId.Nombre}, @{SangreEstabilizacion.ColumnaFolioBancoSangre.Nombre},
            @{SangreEstabilizacion.ColumnaComponente.Nombre}, @{SangreEstabilizacion.ColumnaSolicitadas.Nombre},
            @{SangreEstabilizacion.ColumnaEntregadas.Nombre}, @{SangreEstabilizacion.ColumnaPendientes.Nombre})
        """;

    private static readonly string ConsultaEmpalmes =
        $"""
        SELECT {ColumnasClave}
        FROM {SolicitudCirugia.Tabla}
        WHERE {SolicitudCirugia.ColumnaPacienteUuid.Nombre} = @{SolicitudCirugia.ColumnaPacienteUuid.Nombre}
          AND {SolicitudCirugia.ColumnaId.Nombre} <> @{ParametroSolicitudId}
          AND {SolicitudCirugia.ColumnaEstado.Nombre} = ANY(@{ParametroEstados})
        ORDER BY {SolicitudCirugia.ColumnaId.Nombre}
        """;

    private static readonly string ColumnasCompletas =
        $"""
        s.{SolicitudCirugia.ColumnaId.Nombre} AS {nameof(SolicitudCirugia.Id)},
               s.{SolicitudCirugia.ColumnaFolio.Nombre} AS {nameof(SolicitudCirugia.Folio)},
               s.{SolicitudCirugia.ColumnaModuloOrigen.Nombre} AS {nameof(SolicitudCirugia.ModuloOrigen)},
               s.{SolicitudCirugia.ColumnaFolioReferencia.Nombre} AS {nameof(SolicitudCirugia.FolioReferencia)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(SolicitudCirugia.PacienteUuid)},
               p.{Procedimiento.ColumnaClaveProcedimiento.Nombre} AS {nameof(SolicitudCirugia.ClaveProcedimiento)},
               p.{Procedimiento.ColumnaNombre.Nombre} AS {nameof(SolicitudCirugia.Procedimiento)},
               s.{SolicitudCirugia.ColumnaDiagnostico.Nombre} AS {nameof(SolicitudCirugia.Diagnostico)},
               s.{SolicitudCirugia.ColumnaTipoCirugia.Nombre} AS {nameof(SolicitudCirugia.TipoCirugia)},
               s.{SolicitudCirugia.ColumnaEdadPaciente.Nombre} AS {nameof(SolicitudCirugia.EdadPaciente)},
               s.{SolicitudCirugia.ColumnaPacienteEmbarazada.Nombre} AS {nameof(SolicitudCirugia.PacienteEmbarazada)},
               s.{SolicitudCirugia.ColumnaRequiereSangre.Nombre} AS {nameof(SolicitudCirugia.RequiereSangre)},
               s.{SolicitudCirugia.ColumnaComponenteSangre.Nombre} AS {nameof(SolicitudCirugia.ComponenteSangre)},
               s.{SolicitudCirugia.ColumnaUnidadesSangre.Nombre} AS {nameof(SolicitudCirugia.UnidadesSangre)},
               s.{SolicitudCirugia.ColumnaEstado.Nombre} AS {nameof(SolicitudCirugia.Estado)},
               s.{SolicitudCirugia.ColumnaMotivoRechazo.Nombre} AS {nameof(SolicitudCirugia.MotivoRechazo)},
               s.{SolicitudCirugia.ColumnaFechaSolicitud.Nombre} AS {nameof(SolicitudCirugia.FechaSolicitud)},
               p.{Procedimiento.ColumnaDuracionMinutos.Nombre} AS {nameof(SolicitudCirugia.DuracionMinutos)}
        """;

    private static readonly string ConsultaSangre =
        $"""
        SELECT {SangreEstabilizacion.ColumnaSolicitudId.Nombre} AS {nameof(SangreEstabilizacion.SolicitudId)},
               {SangreEstabilizacion.ColumnaFolioBancoSangre.Nombre} AS {nameof(SangreEstabilizacion.FolioBancoSangre)},
               {SangreEstabilizacion.ColumnaComponente.Nombre} AS {nameof(SangreEstabilizacion.Componente)},
               {SangreEstabilizacion.ColumnaSolicitadas.Nombre} AS {nameof(SangreEstabilizacion.Solicitadas)},
               {SangreEstabilizacion.ColumnaEntregadas.Nombre} AS {nameof(SangreEstabilizacion.Entregadas)},
               {SangreEstabilizacion.ColumnaPendientes.Nombre} AS {nameof(SangreEstabilizacion.Pendientes)}
        FROM {SangreEstabilizacion.Tabla}
        WHERE {SangreEstabilizacion.ColumnaSolicitudId.Nombre} = ANY(@{ParametroSolicitudes})
        ORDER BY {SangreEstabilizacion.ColumnaId.Nombre}
        """;

    private static readonly string JoinProcedimiento =
        $"JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}";

    private static readonly string ConsultaPendientes =
        $"""
        SELECT {ColumnasCompletas}
        FROM {SolicitudCirugia.Tabla} s
        {JoinProcedimiento}
        WHERE s.{SolicitudCirugia.ColumnaEstado.Nombre} = @{SolicitudCirugia.ColumnaEstado.Nombre}
        ORDER BY s.{SolicitudCirugia.ColumnaFechaSolicitud.Nombre}, s.{SolicitudCirugia.ColumnaId.Nombre}
        """;

    private static readonly string Rechazar =
        $"""
        WITH s AS (
            UPDATE {SolicitudCirugia.Tabla}
            SET {SolicitudCirugia.ColumnaEstado.Nombre} = '{Solicitudes.Rechazada}',
                {SolicitudCirugia.ColumnaMotivoRechazo.Nombre} = @{SolicitudCirugia.ColumnaMotivoRechazo.Nombre}
            WHERE {SolicitudCirugia.ColumnaFolio.Nombre} = @{SolicitudCirugia.ColumnaFolio.Nombre}
              AND {SolicitudCirugia.ColumnaEstado.Nombre} = '{Solicitudes.Solicitada}'
            RETURNING *)
        SELECT {ColumnasCompletas}
        FROM s
        {JoinProcedimiento}
        """;

    private static readonly string ConsultaPorFolio =
        $"""
        SELECT {ColumnasClave}
        FROM {SolicitudCirugia.Tabla}
        WHERE {SolicitudCirugia.ColumnaFolio.Nombre} = @{SolicitudCirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string ConsultaEstado =
        $"""
        SELECT s.{SolicitudCirugia.ColumnaFolio.Nombre} AS {nameof(EstadoSolicitud.FolioSolicitud)},
               s.{SolicitudCirugia.ColumnaFolioReferencia.Nombre} AS {nameof(EstadoSolicitud.FolioReferencia)},
               s.{SolicitudCirugia.ColumnaEstado.Nombre} AS {nameof(EstadoSolicitud.Estado)},
               s.{SolicitudCirugia.ColumnaMotivoRechazo.Nombre} AS {nameof(EstadoSolicitud.MotivoRechazo)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(EstadoSolicitud.FolioCirugia)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(EstadoSolicitud.EstadoCirugia)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(EstadoSolicitud.ClaveSala)},
               c.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(EstadoSolicitud.InicioProgramado)},
               c.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(EstadoSolicitud.FinProgramado)},
               m.{MovimientoCirugia.ColumnaTipo.Nombre} AS {nameof(EstadoSolicitud.TipoMovimiento)},
               m.{MovimientoCirugia.ColumnaMotivo.Nombre} AS {nameof(EstadoSolicitud.MotivoMovimiento)},
               m.{MovimientoCirugia.ColumnaFecha.Nombre} AS {nameof(EstadoSolicitud.FechaMovimiento)}
        FROM {SolicitudCirugia.Tabla} s
        LEFT JOIN {Cirugia.Tabla} c ON c.{Cirugia.ColumnaSolicitudId.Nombre} = s.{SolicitudCirugia.ColumnaId.Nombre}
        LEFT JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        LEFT JOIN LATERAL (
            SELECT {MovimientoCirugia.ColumnaTipo.Nombre}, {MovimientoCirugia.ColumnaMotivo.Nombre}, {MovimientoCirugia.ColumnaFecha.Nombre}
            FROM {MovimientoCirugia.Tabla}
            WHERE {MovimientoCirugia.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
            ORDER BY {MovimientoCirugia.ColumnaId.Nombre} DESC
            LIMIT 1
        ) m ON true
        WHERE s.{SolicitudCirugia.ColumnaFolio.Nombre} = @{SolicitudCirugia.ColumnaFolio.Nombre}
          AND s.{SolicitudCirugia.ColumnaModuloOrigen.Nombre} = ANY(@{ParametroModulos})
        """;

    public async Task<long?> ObtenerProcedimientoIdAsync(
        DbTransaction transaccion, string claveProcedimiento, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Procedimiento.ColumnaClaveProcedimiento, claveProcedimiento);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(ConsultaProcedimiento, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<SolicitudCirugia?> InsertarAsync(
        DbTransaction transaccion, SolicitudCirugia solicitud, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        parametros.Add(ParametroPrefijo, Solicitudes.PrefijoFolio, DbType.String, size: Solicitudes.PrefijoFolio.Length);
        List<object?> valores =
        [
            solicitud.ModuloOrigen, solicitud.FolioReferencia, solicitud.ClaveOrigen, solicitud.PacienteUuid,
            solicitud.MedicoSolicitanteUuid, solicitud.ProcedimientoId, solicitud.Diagnostico, solicitud.Cie10,
            solicitud.TipoCirugia, solicitud.EdadPaciente, solicitud.PacienteEmbarazada, solicitud.RequiereSangre,
            solicitud.ComponenteSangre, solicitud.UnidadesSangre, solicitud.Estado, solicitud.FechaSolicitud,
        ];
        for (var indice = 0; indice < ColumnasInsertadas.Count; indice++)
        {
            AgregarParametro(parametros, ColumnasInsertadas[indice], valores[indice]);
        }

        return await transaccion.Connection!.QuerySingleOrDefaultAsync<SolicitudCirugia>(
            new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<SolicitudCirugia> ObtenerPorOrigenAsync(
        DbTransaction transaccion, string moduloOrigen, Guid claveOrigen, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaModuloOrigen, moduloOrigen);
        AgregarParametro(parametros, SolicitudCirugia.ColumnaClaveOrigen, claveOrigen);
        return await transaccion.Connection!.QuerySingleAsync<SolicitudCirugia>(
            new CommandDefinition(ConsultaPorOrigen, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task GuardarSangreEstabilizacionAsync(
        DbTransaction transaccion, long solicitudId, List<SangreEstabilizacion> sangre, CancellationToken cancelacion)
    {
        foreach (var elemento in sangre)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaSolicitudId, solicitudId);
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaFolioBancoSangre, elemento.FolioBancoSangre);
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaComponente, elemento.Componente);
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaSolicitadas, elemento.Solicitadas);
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaEntregadas, elemento.Entregadas);
            AgregarParametro(parametros, SangreEstabilizacion.ColumnaPendientes, elemento.Pendientes);
            await transaccion.Connection!.ExecuteAsync(
                new CommandDefinition(InsertarSangre, parametros, transaccion, cancellationToken: cancelacion));
        }
    }

    public async Task<List<SolicitudCirugia>> ConsultarEmpalmesAsync(
        DbTransaction transaccion, Guid pacienteUuid, long solicitudId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaPacienteUuid, pacienteUuid);
        parametros.Add(ParametroSolicitudId, solicitudId, SolicitudCirugia.ColumnaId.Tipo);
        parametros.Add(ParametroEstados, Solicitudes.EstadosActivos);
        return [.. await transaccion.Connection!.QueryAsync<SolicitudCirugia>(
            new CommandDefinition(ConsultaEmpalmes, parametros, transaccion, cancellationToken: cancelacion))];
    }

    public async Task<List<SolicitudCirugia>> ConsultarPendientesAsync(DbConnection conexion, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaEstado, Solicitudes.Solicitada);
        List<SolicitudCirugia> pendientes = [.. await conexion.QueryAsync<SolicitudCirugia>(
            new CommandDefinition(ConsultaPendientes, parametros, cancellationToken: cancelacion))];
        var porId = pendientes.ToDictionary(solicitud => solicitud.Id);
        var sangre = new DynamicParameters();
        sangre.Add(ParametroSolicitudes, porId.Keys.ToList());
        foreach (var elemento in await conexion.QueryAsync<SangreEstabilizacion>(
            new CommandDefinition(ConsultaSangre, sangre, cancellationToken: cancelacion)))
        {
            porId[elemento.SolicitudId].SangreEstabilizacion.Add(elemento);
        }

        return pendientes;
    }

    public async Task<SolicitudCirugia?> RechazarAsync(
        DbConnection conexion, string folio, string motivo, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaFolio, folio);
        AgregarParametro(parametros, SolicitudCirugia.ColumnaMotivoRechazo, motivo);
        return await conexion.QuerySingleOrDefaultAsync<SolicitudCirugia>(
            new CommandDefinition(Rechazar, parametros, cancellationToken: cancelacion));
    }

    public async Task<SolicitudCirugia?> ObtenerPorFolioAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<SolicitudCirugia>(
            new CommandDefinition(ConsultaPorFolio, parametros, cancellationToken: cancelacion));
    }

    public async Task<EstadoSolicitud?> ConsultarEstadoAsync(
        DbConnection conexion, string folio, List<string> modulosOrigen, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, SolicitudCirugia.ColumnaFolio, folio);
        parametros.Add(ParametroModulos, modulosOrigen);
        return await conexion.QuerySingleOrDefaultAsync<EstadoSolicitud>(
            new CommandDefinition(ConsultaEstado, parametros, cancellationToken: cancelacion));
    }
}
