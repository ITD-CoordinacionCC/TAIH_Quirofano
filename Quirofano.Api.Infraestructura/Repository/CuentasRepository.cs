using System.Data;
using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class CuentasRepository : Repository<Cuenta>, ICuentasRepository
{
    private static readonly Columna Secreto = new("secreto", DbType.String, Cuenta.SecretoLongitudMaxima);

    private static readonly string ConsultaPorCredenciales =
        $"""
        SELECT {Cuenta.ColumnaClientId.Nombre} AS {nameof(Cuenta.ClientId)},
               {Cuenta.ColumnaRol.Nombre} AS {nameof(Cuenta.Rol)},
               {Cuenta.ColumnaModulo.Nombre} AS {nameof(Cuenta.Modulo)}
        FROM {Cuenta.Tabla}
        WHERE {Cuenta.ColumnaClientId.Nombre} = @{Cuenta.ColumnaClientId.Nombre}
          AND {Cuenta.ColumnaActiva.Nombre}
          AND {Cuenta.ColumnaSecretHash.Nombre} = crypt(@{Secreto.Nombre}, {Cuenta.ColumnaSecretHash.Nombre})
        """;

    /// <summary>Solo personal del módulo: las cuentas de servicio tienen módulo.</summary>
    private static readonly string ConsultaActiva =
        $"""
        SELECT {Cuenta.ColumnaClientId.Nombre} AS {nameof(Cuenta.ClientId)},
               {Cuenta.ColumnaRol.Nombre} AS {nameof(Cuenta.Rol)},
               {Cuenta.ColumnaModulo.Nombre} AS {nameof(Cuenta.Modulo)}
        FROM {Cuenta.Tabla}
        WHERE {Cuenta.ColumnaClientId.Nombre} = @{Cuenta.ColumnaClientId.Nombre}
          AND {Cuenta.ColumnaActiva.Nombre}
          AND {Cuenta.ColumnaModulo.Nombre} IS NULL
        """;

    public async Task<Cuenta?> ObtenerActivaAsync(
        DbConnection conexion, DbTransaction transaccion, string clientId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cuenta.ColumnaClientId, clientId);
        return await conexion.QuerySingleOrDefaultAsync<Cuenta>(
            new CommandDefinition(ConsultaActiva, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task<Cuenta?> ObtenerPorCredencialesAsync(
        DbConnection conexion, string clientId, string secreto, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cuenta.ColumnaClientId, clientId);
        AgregarParametro(parametros, Secreto, secreto);

        return await conexion.QuerySingleOrDefaultAsync<Cuenta>(
            new CommandDefinition(ConsultaPorCredenciales, parametros, cancellationToken: cancelacion));
    }
}
