using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class CirugiaSeguraRepository : Repository<FaseCirugiaSegura>, ICirugiaSeguraRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT {Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaEnQuirofano.Id)},
               {Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaEnQuirofano.Folio)},
               {Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaEnQuirofano.Estado)}
        FROM {Cirugia.Tabla}
        WHERE {Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    /// <summary>Dentro de un command: bloquea la cirugía para que dos registros no avancen a la vez.</summary>
    private static readonly string ConsultaCirugiaBloqueada = ConsultaCirugia + "\nFOR UPDATE";

    private static readonly string ConsultaFases =
        $"""
        SELECT {FaseCirugiaSegura.ColumnaCirugiaId.Nombre} AS {nameof(FaseCirugiaSegura.CirugiaId)},
               {FaseCirugiaSegura.ColumnaFase.Nombre} AS {nameof(FaseCirugiaSegura.Fase)},
               {FaseCirugiaSegura.ColumnaResponsable.Nombre} AS {nameof(FaseCirugiaSegura.Responsable)},
               {FaseCirugiaSegura.ColumnaRegistradaEn.Nombre} AS {nameof(FaseCirugiaSegura.RegistradaEn)}
        FROM {FaseCirugiaSegura.Tabla}
        WHERE {FaseCirugiaSegura.ColumnaCirugiaId.Nombre} = @{FaseCirugiaSegura.ColumnaCirugiaId.Nombre}
        ORDER BY {FaseCirugiaSegura.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaConteo =
        $"""
        SELECT {ConteoQuirurgico.ColumnaCirugiaId.Nombre} AS {nameof(ConteoQuirurgico.CirugiaId)},
               {ConteoQuirurgico.ColumnaGasasEntregadas.Nombre} AS {nameof(ConteoQuirurgico.GasasEntregadas)},
               {ConteoQuirurgico.ColumnaGasasContadas.Nombre} AS {nameof(ConteoQuirurgico.GasasContadas)},
               {ConteoQuirurgico.ColumnaInstrumentalEntregado.Nombre} AS {nameof(ConteoQuirurgico.InstrumentalEntregado)},
               {ConteoQuirurgico.ColumnaInstrumentalContado.Nombre} AS {nameof(ConteoQuirurgico.InstrumentalContado)},
               {ConteoQuirurgico.ColumnaInstrumentalNoUtilizado.Nombre} AS {nameof(ConteoQuirurgico.InstrumentalNoUtilizado)},
               {ConteoQuirurgico.ColumnaResponsable.Nombre} AS {nameof(ConteoQuirurgico.Responsable)},
               {ConteoQuirurgico.ColumnaRegistradoEn.Nombre} AS {nameof(ConteoQuirurgico.RegistradoEn)}
        FROM {ConteoQuirurgico.Tabla}
        WHERE {ConteoQuirurgico.ColumnaCirugiaId.Nombre} = @{ConteoQuirurgico.ColumnaCirugiaId.Nombre}
        """;

    private static readonly string InsertarFase =
        $"""
        INSERT INTO {FaseCirugiaSegura.Tabla} ({FaseCirugiaSegura.ColumnaCirugiaId.Nombre}, {FaseCirugiaSegura.ColumnaFase.Nombre},
            {FaseCirugiaSegura.ColumnaResponsable.Nombre}, {FaseCirugiaSegura.ColumnaRegistradaEn.Nombre})
        VALUES (@{FaseCirugiaSegura.ColumnaCirugiaId.Nombre}, @{FaseCirugiaSegura.ColumnaFase.Nombre},
            @{FaseCirugiaSegura.ColumnaResponsable.Nombre}, @{FaseCirugiaSegura.ColumnaRegistradaEn.Nombre})
        """;

    /// <summary>Un recuento reemplaza al anterior: hay un solo conteo por cirugía.</summary>
    private static readonly string GuardarConteo =
        $"""
        INSERT INTO {ConteoQuirurgico.Tabla} ({ConteoQuirurgico.ColumnaCirugiaId.Nombre},
            {ConteoQuirurgico.ColumnaGasasEntregadas.Nombre}, {ConteoQuirurgico.ColumnaGasasContadas.Nombre},
            {ConteoQuirurgico.ColumnaInstrumentalEntregado.Nombre}, {ConteoQuirurgico.ColumnaInstrumentalContado.Nombre},
            {ConteoQuirurgico.ColumnaInstrumentalNoUtilizado.Nombre}, {ConteoQuirurgico.ColumnaResponsable.Nombre},
            {ConteoQuirurgico.ColumnaRegistradoEn.Nombre})
        VALUES (@{ConteoQuirurgico.ColumnaCirugiaId.Nombre},
            @{ConteoQuirurgico.ColumnaGasasEntregadas.Nombre}, @{ConteoQuirurgico.ColumnaGasasContadas.Nombre},
            @{ConteoQuirurgico.ColumnaInstrumentalEntregado.Nombre}, @{ConteoQuirurgico.ColumnaInstrumentalContado.Nombre},
            @{ConteoQuirurgico.ColumnaInstrumentalNoUtilizado.Nombre}, @{ConteoQuirurgico.ColumnaResponsable.Nombre},
            @{ConteoQuirurgico.ColumnaRegistradoEn.Nombre})
        ON CONFLICT ({ConteoQuirurgico.ColumnaCirugiaId.Nombre}) DO UPDATE
        SET {ConteoQuirurgico.ColumnaGasasEntregadas.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaGasasEntregadas.Nombre},
            {ConteoQuirurgico.ColumnaGasasContadas.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaGasasContadas.Nombre},
            {ConteoQuirurgico.ColumnaInstrumentalEntregado.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaInstrumentalEntregado.Nombre},
            {ConteoQuirurgico.ColumnaInstrumentalContado.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaInstrumentalContado.Nombre},
            {ConteoQuirurgico.ColumnaInstrumentalNoUtilizado.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaInstrumentalNoUtilizado.Nombre},
            {ConteoQuirurgico.ColumnaResponsable.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaResponsable.Nombre},
            {ConteoQuirurgico.ColumnaRegistradoEn.Nombre} = EXCLUDED.{ConteoQuirurgico.ColumnaRegistradoEn.Nombre}
        """;

    private static readonly string ActualizarEstado =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaEstado.Nombre} = @{Cirugia.ColumnaEstado.Nombre}
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        """;

    public async Task<CirugiaEnQuirofano?> ObtenerCirugiaAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        var sql = transaccion is null ? ConsultaCirugia : ConsultaCirugiaBloqueada;
        return await conexion.QuerySingleOrDefaultAsync<CirugiaEnQuirofano>(
            new CommandDefinition(sql, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<List<FaseCirugiaSegura>> ConsultarFasesAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, FaseCirugiaSegura.ColumnaCirugiaId, cirugiaId);
        var fases = await conexion.QueryAsync<FaseCirugiaSegura>(
            new CommandDefinition(ConsultaFases, parametros, transaccion, cancellationToken: cancelacion));
        return fases.ToList();
    }

    public async Task<ConteoQuirurgico?> ObtenerConteoAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaCirugiaId, cirugiaId);
        return await conexion.QuerySingleOrDefaultAsync<ConteoQuirurgico>(
            new CommandDefinition(ConsultaConteo, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task RegistrarFaseAsync(DbTransaction transaccion, FaseCirugiaSegura fase, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, FaseCirugiaSegura.ColumnaCirugiaId, fase.CirugiaId);
        AgregarParametro(parametros, FaseCirugiaSegura.ColumnaFase, fase.Fase);
        AgregarParametro(parametros, FaseCirugiaSegura.ColumnaResponsable, fase.Responsable);
        AgregarParametro(parametros, FaseCirugiaSegura.ColumnaRegistradaEn, fase.RegistradaEn);
        await transaccion.Connection!.ExecuteAsync(
            new CommandDefinition(InsertarFase, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task GuardarConteoAsync(DbTransaction transaccion, ConteoQuirurgico conteo, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaCirugiaId, conteo.CirugiaId);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaGasasEntregadas, conteo.GasasEntregadas);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaGasasContadas, conteo.GasasContadas);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaInstrumentalEntregado, conteo.InstrumentalEntregado);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaInstrumentalContado, conteo.InstrumentalContado);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaInstrumentalNoUtilizado, conteo.InstrumentalNoUtilizado);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaResponsable, conteo.Responsable);
        AgregarParametro(parametros, ConteoQuirurgico.ColumnaRegistradoEn, conteo.RegistradoEn);
        await transaccion.Connection!.ExecuteAsync(
            new CommandDefinition(GuardarConteo, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        AgregarParametro(parametros, Cirugia.ColumnaEstado, estado);
        await transaccion.Connection!.ExecuteAsync(
            new CommandDefinition(ActualizarEstado, parametros, transaccion, cancellationToken: cancelacion));
    }
}
