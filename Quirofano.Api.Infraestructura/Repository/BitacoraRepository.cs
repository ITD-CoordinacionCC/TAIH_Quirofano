using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class BitacoraRepository : Repository<AccionBitacora>, IBitacoraRepository
{
    private const string Desde = "desde";
    private const string Hasta = "hasta";
    private const string Equipo = "equipo";

    private static readonly string ConsultaSala =
        $"""
        SELECT {Sala.ColumnaId.Nombre} AS {nameof(SalaBitacora.Id)}, {Sala.ColumnaEstado.Nombre} AS {nameof(SalaBitacora.Estado)}
        FROM {Sala.Tabla}
        WHERE {Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre}
        FOR UPDATE
        """;

    private static readonly string ActualizarSala =
        $"""
        UPDATE {Sala.Tabla} SET {Sala.ColumnaEstado.Nombre} = @{Sala.ColumnaEstado.Nombre}
        WHERE {Sala.ColumnaId.Nombre} = @{Sala.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaEquipo =
        $"""
        SELECT {EquipoMedico.ColumnaId.Nombre} AS {nameof(EquipoMedico.Id)},
               {EquipoMedico.ColumnaNumeroInventario.Nombre} AS {nameof(EquipoMedico.NumeroInventario)},
               {EquipoMedico.ColumnaClaveArticulo.Nombre} AS {nameof(EquipoMedico.ClaveArticulo)},
               {EquipoMedico.ColumnaEstado.Nombre} AS {nameof(EquipoMedico.Estado)}
        FROM {EquipoMedico.Tabla}
        WHERE {EquipoMedico.ColumnaNumeroInventario.Nombre} = @{EquipoMedico.ColumnaNumeroInventario.Nombre}
        FOR UPDATE
        """;

    private static readonly string GuardarEquipo =
        $"""
        INSERT INTO {EquipoMedico.Tabla} ({EquipoMedico.ColumnaNumeroInventario.Nombre}, {EquipoMedico.ColumnaClaveArticulo.Nombre},
                                          {EquipoMedico.ColumnaEstado.Nombre})
        VALUES (@{EquipoMedico.ColumnaNumeroInventario.Nombre}, @{EquipoMedico.ColumnaClaveArticulo.Nombre}, @{EquipoMedico.ColumnaEstado.Nombre})
        ON CONFLICT ({EquipoMedico.ColumnaNumeroInventario.Nombre})
        DO UPDATE SET {EquipoMedico.ColumnaEstado.Nombre} = EXCLUDED.{EquipoMedico.ColumnaEstado.Nombre}
        RETURNING {EquipoMedico.ColumnaId.Nombre}
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {AccionBitacora.Tabla} ({AccionBitacora.ColumnaClave.Nombre}, {AccionBitacora.ColumnaTipo.Nombre},
            {AccionBitacora.ColumnaSalaId.Nombre}, {AccionBitacora.ColumnaClaveArticulo.Nombre}, {AccionBitacora.ColumnaEquipoId.Nombre},
            {AccionBitacora.ColumnaObservaciones.Nombre}, {AccionBitacora.ColumnaEstadoResultante.Nombre},
            {AccionBitacora.ColumnaResponsable.Nombre}, {AccionBitacora.ColumnaRegistradaEn.Nombre})
        VALUES (@{AccionBitacora.ColumnaClave.Nombre}, @{AccionBitacora.ColumnaTipo.Nombre}, @{AccionBitacora.ColumnaSalaId.Nombre},
            @{AccionBitacora.ColumnaClaveArticulo.Nombre}, @{AccionBitacora.ColumnaEquipoId.Nombre}, @{AccionBitacora.ColumnaObservaciones.Nombre},
            @{AccionBitacora.ColumnaEstadoResultante.Nombre}, @{AccionBitacora.ColumnaResponsable.Nombre}, @{AccionBitacora.ColumnaRegistradaEn.Nombre})
        """;

    private static readonly string Consulta =
        $"""
        SELECT b.{AccionBitacora.ColumnaClave.Nombre} AS {nameof(AccionBitacoraRegistrada.Clave)},
               b.{AccionBitacora.ColumnaTipo.Nombre} AS {nameof(AccionBitacoraRegistrada.Tipo)},
               s.{Sala.ColumnaClaveSala.Nombre} AS {nameof(AccionBitacoraRegistrada.ClaveSala)},
               b.{AccionBitacora.ColumnaClaveArticulo.Nombre} AS {nameof(AccionBitacoraRegistrada.ClaveArticulo)},
               e.{EquipoMedico.ColumnaNumeroInventario.Nombre} AS {nameof(AccionBitacoraRegistrada.NumeroInventario)},
               b.{AccionBitacora.ColumnaObservaciones.Nombre} AS {nameof(AccionBitacoraRegistrada.Observaciones)},
               b.{AccionBitacora.ColumnaEstadoResultante.Nombre} AS {nameof(AccionBitacoraRegistrada.EstadoResultante)},
               b.{AccionBitacora.ColumnaResponsable.Nombre} AS {nameof(AccionBitacoraRegistrada.Responsable)},
               b.{AccionBitacora.ColumnaRegistradaEn.Nombre} AS {nameof(AccionBitacoraRegistrada.RegistradaEn)}
        FROM {AccionBitacora.Tabla} b
        LEFT JOIN {Sala.Tabla} s ON s.{Sala.ColumnaId.Nombre} = b.{AccionBitacora.ColumnaSalaId.Nombre}
        LEFT JOIN {EquipoMedico.Tabla} e ON e.{EquipoMedico.ColumnaId.Nombre} = b.{AccionBitacora.ColumnaEquipoId.Nombre}
        WHERE b.{AccionBitacora.ColumnaRegistradaEn.Nombre} >= @{Desde} AND b.{AccionBitacora.ColumnaRegistradaEn.Nombre} < @{Hasta}
          AND (@{Sala.ColumnaClaveSala.Nombre} IS NULL OR s.{Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre})
          AND (@{Equipo} IS NULL OR e.{EquipoMedico.ColumnaNumeroInventario.Nombre} = @{Equipo}
               OR b.{AccionBitacora.ColumnaClaveArticulo.Nombre} = @{Equipo})
          AND (@{AccionBitacora.ColumnaTipo.Nombre} IS NULL OR b.{AccionBitacora.ColumnaTipo.Nombre} = @{AccionBitacora.ColumnaTipo.Nombre})
        ORDER BY b.{AccionBitacora.ColumnaRegistradaEn.Nombre}, b.{AccionBitacora.ColumnaId.Nombre}
        """;

    public async Task<SalaBitacora?> ObtenerSalaAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaClaveSala, claveSala);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<SalaBitacora>(
            new CommandDefinition(ConsultaSala, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task CambiarEstadoSalaAsync(DbTransaction transaccion, long salaId, string estado, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaId, salaId);
        AgregarParametro(parametros, Sala.ColumnaEstado, estado);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(ActualizarSala, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<EquipoMedico?> ObtenerEquipoAsync(DbTransaction transaccion, string numeroInventario, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoMedico.ColumnaNumeroInventario, numeroInventario);
        return await transaccion.Connection!.QuerySingleOrDefaultAsync<EquipoMedico>(
            new CommandDefinition(ConsultaEquipo, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<long> GuardarEquipoAsync(DbTransaction transaccion, EquipoMedico equipo, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EquipoMedico.ColumnaNumeroInventario, equipo.NumeroInventario);
        AgregarParametro(parametros, EquipoMedico.ColumnaClaveArticulo, equipo.ClaveArticulo);
        AgregarParametro(parametros, EquipoMedico.ColumnaEstado, equipo.Estado);
        return await transaccion.Connection!.ExecuteScalarAsync<long>(
            new CommandDefinition(GuardarEquipo, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task InsertarAsync(DbTransaction transaccion, AccionBitacora accion, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, AccionBitacora.ColumnaClave, accion.Clave);
        AgregarParametro(parametros, AccionBitacora.ColumnaTipo, accion.Tipo);
        AgregarParametro(parametros, AccionBitacora.ColumnaSalaId, accion.SalaId);
        AgregarParametro(parametros, AccionBitacora.ColumnaClaveArticulo, accion.ClaveArticulo);
        AgregarParametro(parametros, AccionBitacora.ColumnaEquipoId, accion.EquipoId);
        AgregarParametro(parametros, AccionBitacora.ColumnaObservaciones, accion.Observaciones);
        AgregarParametro(parametros, AccionBitacora.ColumnaEstadoResultante, accion.EstadoResultante);
        AgregarParametro(parametros, AccionBitacora.ColumnaResponsable, accion.Responsable);
        AgregarParametro(parametros, AccionBitacora.ColumnaRegistradaEn, accion.RegistradaEn);
        await transaccion.Connection!.ExecuteAsync(new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<List<AccionBitacoraRegistrada>> ConsultarAsync(DbConnection conexion, FiltroBitacora filtro, CancellationToken cancelacion)
    {
        var inicio = filtro.Fecha.ToDateTime(TimeOnly.MinValue);
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, AccionBitacora.ColumnaRegistradaEn with { Nombre = Desde }, inicio);
        AgregarParametro(parametros, AccionBitacora.ColumnaRegistradaEn with { Nombre = Hasta }, inicio.AddDays(1));
        AgregarParametro(parametros, Sala.ColumnaClaveSala, filtro.ClaveSala);
        AgregarParametro(parametros, AccionBitacora.ColumnaClaveArticulo with { Nombre = Equipo }, filtro.Equipo);
        AgregarParametro(parametros, AccionBitacora.ColumnaTipo, filtro.Tipo);
        var acciones = await conexion.QueryAsync<AccionBitacoraRegistrada>(new CommandDefinition(Consulta, parametros, cancellationToken: cancelacion));
        return acciones.ToList();
    }
}
