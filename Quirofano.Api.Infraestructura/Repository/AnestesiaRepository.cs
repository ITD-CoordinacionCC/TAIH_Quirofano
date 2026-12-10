using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class AnestesiaRepository : Repository<RegistroAnestesico>, IAnestesiaRepository
{
    private static readonly string ConsultaAnestesia =
        $"""
        SELECT {RegistroAnestesico.ColumnaId.Nombre} AS {nameof(RegistroAnestesico.Id)},
               {RegistroAnestesico.ColumnaCirugiaId.Nombre} AS {nameof(RegistroAnestesico.CirugiaId)},
               {RegistroAnestesico.ColumnaTipoAnestesia.Nombre} AS {nameof(RegistroAnestesico.TipoAnestesia)},
               {RegistroAnestesico.ColumnaClasificacionAsa.Nombre} AS {nameof(RegistroAnestesico.ClasificacionAsa)},
               {RegistroAnestesico.ColumnaHoraInicio.Nombre} AS {nameof(RegistroAnestesico.HoraInicio)},
               {RegistroAnestesico.ColumnaHoraFin.Nombre} AS {nameof(RegistroAnestesico.HoraFin)},
               {RegistroAnestesico.ColumnaAnestesiologoUuid.Nombre} AS {nameof(RegistroAnestesico.AnestesiologoUuid)},
               {RegistroAnestesico.ColumnaFolioDocumento.Nombre} AS {nameof(RegistroAnestesico.FolioDocumento)},
               {RegistroAnestesico.ColumnaResponsable.Nombre} AS {nameof(RegistroAnestesico.Responsable)},
               {RegistroAnestesico.ColumnaRegistradaEn.Nombre} AS {nameof(RegistroAnestesico.RegistradaEn)}
        FROM {RegistroAnestesico.Tabla}
        WHERE {RegistroAnestesico.ColumnaCirugiaId.Nombre} = @{RegistroAnestesico.ColumnaCirugiaId.Nombre}
        """;

    private static readonly string ConsultaMedicamentos =
        $"""
        SELECT {MedicamentoAnestesia.ColumnaNombre.Nombre} AS {nameof(MedicamentoAnestesia.Nombre)},
               {MedicamentoAnestesia.ColumnaDosis.Nombre} AS {nameof(MedicamentoAnestesia.Dosis)},
               {MedicamentoAnestesia.ColumnaVia.Nombre} AS {nameof(MedicamentoAnestesia.Via)}
        FROM {MedicamentoAnestesia.Tabla}
        WHERE {MedicamentoAnestesia.ColumnaAnestesiaId.Nombre} = @{MedicamentoAnestesia.ColumnaAnestesiaId.Nombre}
        ORDER BY {MedicamentoAnestesia.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaEventos =
        $"""
        SELECT {EventoAnestesia.ColumnaHora.Nombre} AS {nameof(EventoAnestesia.Hora)},
               {EventoAnestesia.ColumnaDescripcion.Nombre} AS {nameof(EventoAnestesia.Descripcion)}
        FROM {EventoAnestesia.Tabla}
        WHERE {EventoAnestesia.ColumnaAnestesiaId.Nombre} = @{EventoAnestesia.ColumnaAnestesiaId.Nombre}
        ORDER BY {EventoAnestesia.ColumnaHora.Nombre}, {EventoAnestesia.ColumnaId.Nombre}
        """;

    /// <summary>La restricción única de cirugia_id deja un solo registro por cirugía (QX-08.3).</summary>
    private static readonly string InsertarAnestesia =
        $"""
        INSERT INTO {RegistroAnestesico.Tabla} ({RegistroAnestesico.ColumnaCirugiaId.Nombre}, {RegistroAnestesico.ColumnaTipoAnestesia.Nombre},
            {RegistroAnestesico.ColumnaClasificacionAsa.Nombre}, {RegistroAnestesico.ColumnaHoraInicio.Nombre},
            {RegistroAnestesico.ColumnaHoraFin.Nombre}, {RegistroAnestesico.ColumnaAnestesiologoUuid.Nombre},
            {RegistroAnestesico.ColumnaFolioDocumento.Nombre}, {RegistroAnestesico.ColumnaResponsable.Nombre},
            {RegistroAnestesico.ColumnaRegistradaEn.Nombre})
        VALUES (@{RegistroAnestesico.ColumnaCirugiaId.Nombre}, @{RegistroAnestesico.ColumnaTipoAnestesia.Nombre},
            @{RegistroAnestesico.ColumnaClasificacionAsa.Nombre}, @{RegistroAnestesico.ColumnaHoraInicio.Nombre},
            @{RegistroAnestesico.ColumnaHoraFin.Nombre}, @{RegistroAnestesico.ColumnaAnestesiologoUuid.Nombre},
            @{RegistroAnestesico.ColumnaFolioDocumento.Nombre}, @{RegistroAnestesico.ColumnaResponsable.Nombre},
            @{RegistroAnestesico.ColumnaRegistradaEn.Nombre})
        ON CONFLICT ({RegistroAnestesico.ColumnaCirugiaId.Nombre}) DO NOTHING
        RETURNING {RegistroAnestesico.ColumnaId.Nombre}
        """;

    private static readonly string InsertarMedicamento =
        $"""
        INSERT INTO {MedicamentoAnestesia.Tabla} ({MedicamentoAnestesia.ColumnaAnestesiaId.Nombre}, {MedicamentoAnestesia.ColumnaNombre.Nombre},
            {MedicamentoAnestesia.ColumnaDosis.Nombre}, {MedicamentoAnestesia.ColumnaVia.Nombre})
        VALUES (@{MedicamentoAnestesia.ColumnaAnestesiaId.Nombre}, @{MedicamentoAnestesia.ColumnaNombre.Nombre},
            @{MedicamentoAnestesia.ColumnaDosis.Nombre}, @{MedicamentoAnestesia.ColumnaVia.Nombre})
        """;

    private static readonly string InsertarEvento =
        $"""
        INSERT INTO {EventoAnestesia.Tabla} ({EventoAnestesia.ColumnaAnestesiaId.Nombre}, {EventoAnestesia.ColumnaHora.Nombre},
            {EventoAnestesia.ColumnaDescripcion.Nombre})
        VALUES (@{EventoAnestesia.ColumnaAnestesiaId.Nombre}, @{EventoAnestesia.ColumnaHora.Nombre}, @{EventoAnestesia.ColumnaDescripcion.Nombre})
        """;

    public async Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaConPaciente>(
            new CommandDefinition(ConsultasCirugia.ConPaciente, parametros, cancellationToken: cancelacion));
    }

    public async Task<(RegistroAnestesico Anestesia, List<MedicamentoAnestesia> Medicamentos, List<EventoAnestesia> Eventos)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RegistroAnestesico.ColumnaCirugiaId, cirugiaId);
        var anestesia = await conexion.QuerySingleOrDefaultAsync<RegistroAnestesico>(
            new CommandDefinition(ConsultaAnestesia, parametros, cancellationToken: cancelacion));
        if (anestesia is null)
        {
            return null;
        }

        var deLaAnestesia = new DynamicParameters();
        AgregarParametro(deLaAnestesia, MedicamentoAnestesia.ColumnaAnestesiaId, anestesia.Id);
        var medicamentos = await conexion.QueryAsync<MedicamentoAnestesia>(
            new CommandDefinition(ConsultaMedicamentos, deLaAnestesia, cancellationToken: cancelacion));
        var eventos = await conexion.QueryAsync<EventoAnestesia>(
            new CommandDefinition(ConsultaEventos, deLaAnestesia, cancellationToken: cancelacion));
        return (anestesia, medicamentos.ToList(), eventos.ToList());
    }

    public async Task<long?> InsertarAsync(DbTransaction transaccion, RegistroAnestesico anestesia, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, RegistroAnestesico.ColumnaCirugiaId, anestesia.CirugiaId);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaTipoAnestesia, anestesia.TipoAnestesia);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaClasificacionAsa, anestesia.ClasificacionAsa);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaHoraInicio, anestesia.HoraInicio);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaHoraFin, anestesia.HoraFin);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaAnestesiologoUuid, anestesia.AnestesiologoUuid);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaFolioDocumento, anestesia.FolioDocumento);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaResponsable, anestesia.Responsable);
        AgregarParametro(parametros, RegistroAnestesico.ColumnaRegistradaEn, anestesia.RegistradaEn);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(InsertarAnestesia, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task InsertarMedicamentosAsync(
        DbTransaction transaccion, long anestesiaId, List<MedicamentoAnestesia> medicamentos, CancellationToken cancelacion)
    {
        foreach (var medicamento in medicamentos)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, MedicamentoAnestesia.ColumnaAnestesiaId, anestesiaId);
            AgregarParametro(parametros, MedicamentoAnestesia.ColumnaNombre, medicamento.Nombre);
            AgregarParametro(parametros, MedicamentoAnestesia.ColumnaDosis, medicamento.Dosis);
            AgregarParametro(parametros, MedicamentoAnestesia.ColumnaVia, medicamento.Via);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarMedicamento, parametros, transaccion, cancellationToken: cancelacion));
        }
    }

    public async Task InsertarEventosAsync(DbTransaction transaccion, long anestesiaId, List<EventoAnestesia> eventos, CancellationToken cancelacion)
    {
        foreach (var evento in eventos)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, EventoAnestesia.ColumnaAnestesiaId, anestesiaId);
            AgregarParametro(parametros, EventoAnestesia.ColumnaHora, evento.Hora);
            AgregarParametro(parametros, EventoAnestesia.ColumnaDescripcion, evento.Descripcion);
            await transaccion.Connection!.ExecuteAsync(new CommandDefinition(InsertarEvento, parametros, transaccion, cancellationToken: cancelacion));
        }
    }
}
