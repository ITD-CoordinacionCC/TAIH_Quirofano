using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class ProcedimientosRepository : Repository<Procedimiento>, IProcedimientosRepository
{
    private static readonly string Consulta =
        $"""
        SELECT {Procedimiento.ColumnaClaveProcedimiento.Nombre} AS {nameof(Procedimiento.ClaveProcedimiento)},
               {Procedimiento.ColumnaNombre.Nombre} AS {nameof(Procedimiento.Nombre)},
               {Procedimiento.ColumnaEspecialidad.Nombre} AS {nameof(Procedimiento.Especialidad)},
               {Procedimiento.ColumnaDuracionMinutos.Nombre} AS {nameof(Procedimiento.DuracionMinutos)}
        FROM {Procedimiento.Tabla}
        ORDER BY {Procedimiento.ColumnaClaveProcedimiento.Nombre}
        """;

    public async Task<List<Procedimiento>> ConsultarAsync(DbConnection conexion, CancellationToken cancelacion) =>
        [.. await conexion.QueryAsync<Procedimiento>(new CommandDefinition(Consulta, cancellationToken: cancelacion))];
}
