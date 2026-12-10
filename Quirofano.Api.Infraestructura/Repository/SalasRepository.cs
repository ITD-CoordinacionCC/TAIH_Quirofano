using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class SalasRepository : Repository<Sala>, ISalasRepository
{
    private static readonly string Columnas =
        $"""
        {Sala.ColumnaClaveSala.Nombre} AS {nameof(Sala.ClaveSala)},
               {Sala.ColumnaNombre.Nombre} AS {nameof(Sala.Nombre)},
               {Sala.ColumnaTipo.Nombre} AS {nameof(Sala.Tipo)},
               {Sala.ColumnaEstado.Nombre} AS {nameof(Sala.Estado)}
        """;

    /// <summary>ON CONFLICT: una clave repetida no guarda nada y no regresa fila (QX-01.2).</summary>
    private static readonly string InsertarSala =
        $"""
        INSERT INTO {Sala.Tabla} ({Sala.ColumnaClaveSala.Nombre}, {Sala.ColumnaNombre.Nombre},
                                  {Sala.ColumnaTipo.Nombre}, {Sala.ColumnaEstado.Nombre})
        VALUES (@{Sala.ColumnaClaveSala.Nombre}, @{Sala.ColumnaNombre.Nombre},
                @{Sala.ColumnaTipo.Nombre}, @{Sala.ColumnaEstado.Nombre})
        ON CONFLICT ({Sala.ColumnaClaveSala.Nombre}) DO NOTHING
        RETURNING {Columnas}
        """;

    private static readonly string ConsultaSalas =
        $"""
        SELECT {Columnas}
        FROM {Sala.Tabla}
        ORDER BY {Sala.ColumnaClaveSala.Nombre}
        """;

    private static readonly string ActualizarEstado =
        $"""
        UPDATE {Sala.Tabla}
        SET {Sala.ColumnaEstado.Nombre} = @{Sala.ColumnaEstado.Nombre}
        WHERE {Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre}
        RETURNING {Columnas}
        """;

    /// <summary>Lista de constantes, no de datos del usuario: Npgsql la manda como text[].</summary>
    private const string ParametroEstadosConAcceso = "estados_con_acceso";

    private static readonly string ConsultaAcceso =
        $"""
        SELECT s.{Sala.ColumnaClaveSala.Nombre} AS {nameof(AccesoSala.ClaveSala)},
               (SELECT c.{Cirugia.ColumnaFolio.Nombre}
                FROM {Cirugia.Tabla} c
                JOIN {EquipoQuirurgico.Tabla} e ON e.{EquipoQuirurgico.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
                WHERE c.{Cirugia.ColumnaSalaId.Nombre} = s.{Sala.ColumnaId.Nombre}
                  AND c.{Cirugia.ColumnaEstado.Nombre} = ANY(@{ParametroEstadosConAcceso})
                  AND e.{EquipoQuirurgico.ColumnaPersonalUuid.Nombre} = @{EquipoQuirurgico.ColumnaPersonalUuid.Nombre}
                ORDER BY c.{Cirugia.ColumnaId.Nombre}
                LIMIT 1) AS {nameof(AccesoSala.FolioCirugia)}
        FROM {Sala.Tabla} s
        WHERE s.{Sala.ColumnaClaveSala.Nombre} = @{Sala.ColumnaClaveSala.Nombre}
        """;

    public async Task<Sala?> RegistrarAsync(DbConnection conexion, Sala sala, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaClaveSala, sala.ClaveSala);
        AgregarParametro(parametros, Sala.ColumnaNombre, sala.Nombre);
        AgregarParametro(parametros, Sala.ColumnaTipo, sala.Tipo);
        AgregarParametro(parametros, Sala.ColumnaEstado, sala.Estado);
        return await conexion.QuerySingleOrDefaultAsync<Sala>(
            new CommandDefinition(InsertarSala, parametros, cancellationToken: cancelacion));
    }

    public async Task<List<Sala>> ConsultarAsync(DbConnection conexion, CancellationToken cancelacion) =>
        [.. await conexion.QueryAsync<Sala>(new CommandDefinition(ConsultaSalas, cancellationToken: cancelacion))];

    public async Task<Sala?> CambiarEstadoAsync(
        DbConnection conexion, string claveSala, string estado, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaClaveSala, claveSala);
        AgregarParametro(parametros, Sala.ColumnaEstado, estado);
        return await conexion.QuerySingleOrDefaultAsync<Sala>(
            new CommandDefinition(ActualizarEstado, parametros, cancellationToken: cancelacion));
    }

    public async Task<AccesoSala?> ConsultarAccesoAsync(
        DbConnection conexion, string claveSala, Guid personalUuid, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Sala.ColumnaClaveSala, claveSala);
        AgregarParametro(parametros, EquipoQuirurgico.ColumnaPersonalUuid, personalUuid);
        parametros.Add(ParametroEstadosConAcceso, EstadosCirugia.ConAccesoASala);
        return await conexion.QuerySingleOrDefaultAsync<AccesoSala>(
            new CommandDefinition(ConsultaAcceso, parametros, cancellationToken: cancelacion));
    }
}
