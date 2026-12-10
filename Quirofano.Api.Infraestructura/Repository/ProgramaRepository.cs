using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class ProgramaRepository : Repository<Cirugia>, IProgramaRepository
{
    private const string Desde = "desde";
    private const string Hasta = "hasta";

    private static readonly string Consulta =
        $"""
        SELECT c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaDelPrograma.Folio)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(CirugiaDelPrograma.ClaveSala)},
               p.{Procedimiento.ColumnaNombre.Nombre} AS {nameof(CirugiaDelPrograma.Procedimiento)},
               s.{SolicitudCirugia.ColumnaTipoCirugia.Nombre} AS {nameof(CirugiaDelPrograma.TipoCirugia)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaDelPrograma.PacienteUuid)},
               c.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(CirugiaDelPrograma.InicioProgramado)},
               c.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(CirugiaDelPrograma.FinProgramado)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaDelPrograma.Estado)}
        FROM {Cirugia.Tabla} c
        JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}
        WHERE c.{Cirugia.ColumnaInicioProgramado.Nombre} >= @{Desde} AND c.{Cirugia.ColumnaInicioProgramado.Nombre} < @{Hasta}
          AND (@{Sala.ColumnaClaveSala.Nombre} IS NULL OR sa.{Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre})
          AND (@{Cirugia.ColumnaEstado.Nombre} IS NULL OR c.{Cirugia.ColumnaEstado.Nombre} = @{Cirugia.ColumnaEstado.Nombre})
        ORDER BY c.{Cirugia.ColumnaInicioProgramado.Nombre}, sa.{Sala.ColumnaClaveSala.Nombre}, c.{Cirugia.ColumnaFolio.Nombre}
        """;

    public async Task<List<CirugiaDelPrograma>> ConsultarAsync(DbConnection conexion, FiltroPrograma filtro, CancellationToken cancelacion)
    {
        var inicio = filtro.Fecha.ToDateTime(TimeOnly.MinValue);
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado with { Nombre = Desde }, inicio);
        AgregarParametro(parametros, Cirugia.ColumnaInicioProgramado with { Nombre = Hasta }, inicio.AddDays(1));
        AgregarParametro(parametros, Sala.ColumnaClaveSala, filtro.ClaveSala);
        AgregarParametro(parametros, Cirugia.ColumnaEstado, filtro.Estado);
        var cirugias = await conexion.QueryAsync<CirugiaDelPrograma>(new CommandDefinition(Consulta, parametros, cancellationToken: cancelacion));
        return cirugias.ToList();
    }
}
