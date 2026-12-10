using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class EntregaRepository : Repository<EntregaRecuperacion>, IEntregaRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaParaEntregar.Id)},
               c.{Cirugia.ColumnaClave.Nombre} AS {nameof(CirugiaParaEntregar.Clave)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaParaEntregar.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaParaEntregar.Estado)},
               c.{Cirugia.ColumnaFolioReservaCama.Nombre} AS {nameof(CirugiaParaEntregar.FolioReservaCama)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaParaEntregar.PacienteUuid)},
               p.{Procedimiento.ColumnaNombre.Nombre} AS {nameof(CirugiaParaEntregar.Procedimiento)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string ConsultaEntrega =
        $"""
        SELECT {EntregaRecuperacion.ColumnaCirugiaId.Nombre} AS {nameof(EntregaRecuperacion.CirugiaId)},
               {EntregaRecuperacion.ColumnaFolioIngreso.Nombre} AS {nameof(EntregaRecuperacion.FolioIngreso)},
               {EntregaRecuperacion.ColumnaTipoAnestesia.Nombre} AS {nameof(EntregaRecuperacion.TipoAnestesia)},
               {EntregaRecuperacion.ColumnaIndicaciones.Nombre} AS {nameof(EntregaRecuperacion.Indicaciones)},
               {EntregaRecuperacion.ColumnaEntregadoPorUuid.Nombre} AS {nameof(EntregaRecuperacion.EntregadoPorUuid)},
               {EntregaRecuperacion.ColumnaHoraSalidaSala.Nombre} AS {nameof(EntregaRecuperacion.HoraSalidaSala)},
               {EntregaRecuperacion.ColumnaResponsable.Nombre} AS {nameof(EntregaRecuperacion.Responsable)}
        FROM {EntregaRecuperacion.Tabla}
        WHERE {EntregaRecuperacion.ColumnaCirugiaId.Nombre} = @{EntregaRecuperacion.ColumnaCirugiaId.Nombre}
        """;

    /// <summary>La restricción única de cirugia_id decide qué entrega queda si llegan dos a la vez.</summary>
    private static readonly string InsertarEntrega =
        $"""
        INSERT INTO {EntregaRecuperacion.Tabla} ({EntregaRecuperacion.ColumnaCirugiaId.Nombre}, {EntregaRecuperacion.ColumnaFolioIngreso.Nombre},
            {EntregaRecuperacion.ColumnaTipoAnestesia.Nombre}, {EntregaRecuperacion.ColumnaIndicaciones.Nombre},
            {EntregaRecuperacion.ColumnaEntregadoPorUuid.Nombre}, {EntregaRecuperacion.ColumnaHoraSalidaSala.Nombre},
            {EntregaRecuperacion.ColumnaResponsable.Nombre})
        VALUES (@{EntregaRecuperacion.ColumnaCirugiaId.Nombre}, @{EntregaRecuperacion.ColumnaFolioIngreso.Nombre},
            @{EntregaRecuperacion.ColumnaTipoAnestesia.Nombre}, @{EntregaRecuperacion.ColumnaIndicaciones.Nombre},
            @{EntregaRecuperacion.ColumnaEntregadoPorUuid.Nombre}, @{EntregaRecuperacion.ColumnaHoraSalidaSala.Nombre},
            @{EntregaRecuperacion.ColumnaResponsable.Nombre})
        ON CONFLICT ({EntregaRecuperacion.ColumnaCirugiaId.Nombre}) DO NOTHING
        """;

    public async Task<CirugiaParaEntregar?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaParaEntregar>(
            new CommandDefinition(ConsultaCirugia, parametros, cancellationToken: cancelacion));
    }

    public async Task<EntregaRecuperacion?> ObtenerAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaCirugiaId, cirugiaId);
        return await conexion.QuerySingleOrDefaultAsync<EntregaRecuperacion>(
            new CommandDefinition(ConsultaEntrega, parametros, cancellationToken: cancelacion));
    }

    public async Task<bool> RegistrarAsync(DbConnection conexion, EntregaRecuperacion entrega, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaCirugiaId, entrega.CirugiaId);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaFolioIngreso, entrega.FolioIngreso);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaTipoAnestesia, entrega.TipoAnestesia);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaIndicaciones, entrega.Indicaciones);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaEntregadoPorUuid, entrega.EntregadoPorUuid);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaHoraSalidaSala, entrega.HoraSalidaSala);
        AgregarParametro(parametros, EntregaRecuperacion.ColumnaResponsable, entrega.Responsable);
        return await conexion.ExecuteAsync(new CommandDefinition(InsertarEntrega, parametros, cancellationToken: cancelacion)) == 1;
    }
}
