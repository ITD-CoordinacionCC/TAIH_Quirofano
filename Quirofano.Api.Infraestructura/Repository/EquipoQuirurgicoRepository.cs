using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class EquipoQuirurgicoRepository : Repository<EquipoQuirurgico>, IEquipoQuirurgicoRepository
{
    private static readonly string Consulta =
        $"""
        SELECT {EquipoQuirurgico.ColumnaCirugiaId.Nombre} AS {nameof(EquipoQuirurgico.CirugiaId)},
               {EquipoQuirurgico.ColumnaPersonalUuid.Nombre} AS {nameof(EquipoQuirurgico.PersonalUuid)},
               {EquipoQuirurgico.ColumnaRol.Nombre} AS {nameof(EquipoQuirurgico.Rol)},
               {EquipoQuirurgico.ColumnaNombreCompleto.Nombre} AS {nameof(EquipoQuirurgico.NombreCompleto)}
        FROM {EquipoQuirurgico.Tabla}
        WHERE {EquipoQuirurgico.ColumnaCirugiaId.Nombre} = @{EquipoQuirurgico.ColumnaCirugiaId.Nombre}
        ORDER BY {EquipoQuirurgico.ColumnaId.Nombre}
        """;

    /// <summary>Candado de transacción por persona: se libera solo con el commit o el rollback.</summary>
    private static readonly string Bloquear =
        $"SELECT pg_advisory_xact_lock(hashtextextended(@{EquipoQuirurgico.ColumnaPersonalUuid.Nombre}::text, 0))";

    /// <summary>
    /// Intervalo semiabierto [inicio, fin), como la restricción de salas: una cirugía que empieza
    /// cuando termina otra no se empalma. Solo cuentan las cirugías activas.
    /// </summary>
    private static readonly string Empalme =
        $"""
        SELECT otra.{Cirugia.ColumnaFolio.Nombre} AS {nameof(EmpalmePersonal.Folio)},
               otra.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(EmpalmePersonal.InicioProgramado)},
               otra.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(EmpalmePersonal.FinProgramado)}
        FROM {Cirugia.Tabla} esta
        JOIN {Cirugia.Tabla} otra
          ON otra.{Cirugia.ColumnaId.Nombre} <> esta.{Cirugia.ColumnaId.Nombre}
         AND tsrange(otra.{Cirugia.ColumnaInicioProgramado.Nombre}, otra.{Cirugia.ColumnaFinProgramado.Nombre})
             && tsrange(esta.{Cirugia.ColumnaInicioProgramado.Nombre}, esta.{Cirugia.ColumnaFinProgramado.Nombre})
         AND otra.{Cirugia.ColumnaEstado.Nombre} IN ('{EstadosCirugia.Programada}', '{EstadosCirugia.EnPreparacion}', '{EstadosCirugia.EnCurso}')
        JOIN {EquipoQuirurgico.Tabla} e
          ON e.{EquipoQuirurgico.ColumnaCirugiaId.Nombre} = otra.{Cirugia.ColumnaId.Nombre}
         AND e.{EquipoQuirurgico.ColumnaPersonalUuid.Nombre} = @{EquipoQuirurgico.ColumnaPersonalUuid.Nombre}
        WHERE esta.{Cirugia.ColumnaId.Nombre} = @{EquipoQuirurgico.ColumnaCirugiaId.Nombre}
        ORDER BY otra.{Cirugia.ColumnaInicioProgramado.Nombre}
        LIMIT 1
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {EquipoQuirurgico.Tabla} ({EquipoQuirurgico.ColumnaCirugiaId.Nombre}, {EquipoQuirurgico.ColumnaPersonalUuid.Nombre},
            {EquipoQuirurgico.ColumnaRol.Nombre}, {EquipoQuirurgico.ColumnaNombreCompleto.Nombre})
        VALUES (@{EquipoQuirurgico.ColumnaCirugiaId.Nombre}, @{EquipoQuirurgico.ColumnaPersonalUuid.Nombre},
            @{EquipoQuirurgico.ColumnaRol.Nombre}, @{EquipoQuirurgico.ColumnaNombreCompleto.Nombre})
        """;

    public async Task<List<EquipoQuirurgico>> ConsultarAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaCirugiaId, cirugiaId);
        var equipo = await conexion.QueryAsync<EquipoQuirurgico>(
            new CommandDefinition(Consulta, parametros, transaccion, cancellationToken: cancelacion));
        return equipo.ToList();
    }

    public async Task BloquearPersonaAsync(DbTransaction transaccion, Guid personalUuid, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaPersonalUuid, personalUuid);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(Bloquear, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<EmpalmePersonal?> BuscarEmpalmeAsync(
        DbTransaction transaccion, long cirugiaId, Guid personalUuid, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaCirugiaId, cirugiaId);
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaPersonalUuid, personalUuid);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<EmpalmePersonal>(
            new CommandDefinition(Empalme, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task InsertarAsync(DbTransaction transaccion, EquipoQuirurgico integrante, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaCirugiaId, integrante.CirugiaId);
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaPersonalUuid, integrante.PersonalUuid);
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaRol, integrante.Rol);
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaNombreCompleto, integrante.NombreCompleto);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
    }
}
