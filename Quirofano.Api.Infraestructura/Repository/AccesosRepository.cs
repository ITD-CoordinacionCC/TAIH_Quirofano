using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class AccesosRepository : Repository<AccesoApi>, IAccesosRepository
{
    private const string Desde = "desde";
    private const string Hasta = "hasta";

    private static readonly string Insertar =
        $"""
        INSERT INTO {AccesoApi.Tabla} ({AccesoApi.ColumnaFecha.Nombre}, {AccesoApi.ColumnaUsuario.Nombre}, {AccesoApi.ColumnaRol.Nombre},
            {AccesoApi.ColumnaMetodo.Nombre}, {AccesoApi.ColumnaRuta.Nombre}, {AccesoApi.ColumnaCodigoRespuesta.Nombre}, {AccesoApi.ColumnaIp.Nombre})
        VALUES (@{AccesoApi.ColumnaFecha.Nombre}, @{AccesoApi.ColumnaUsuario.Nombre}, @{AccesoApi.ColumnaRol.Nombre},
            @{AccesoApi.ColumnaMetodo.Nombre}, @{AccesoApi.ColumnaRuta.Nombre}, @{AccesoApi.ColumnaCodigoRespuesta.Nombre}, @{AccesoApi.ColumnaIp.Nombre})
        """;

    private static readonly string Consulta =
        $"""
        SELECT {AccesoApi.ColumnaFecha.Nombre} AS {nameof(AccesoApi.Fecha)},
               {AccesoApi.ColumnaUsuario.Nombre} AS {nameof(AccesoApi.Usuario)},
               {AccesoApi.ColumnaRol.Nombre} AS {nameof(AccesoApi.Rol)},
               {AccesoApi.ColumnaMetodo.Nombre} AS {nameof(AccesoApi.Metodo)},
               {AccesoApi.ColumnaRuta.Nombre} AS {nameof(AccesoApi.Ruta)},
               {AccesoApi.ColumnaCodigoRespuesta.Nombre} AS {nameof(AccesoApi.CodigoRespuesta)},
               {AccesoApi.ColumnaIp.Nombre} AS {nameof(AccesoApi.Ip)}
        FROM {AccesoApi.Tabla}
        WHERE {AccesoApi.ColumnaFecha.Nombre} BETWEEN @{Desde} AND @{Hasta}
        ORDER BY {AccesoApi.ColumnaFecha.Nombre}, {AccesoApi.ColumnaId.Nombre}
        """;

    public async Task InsertarAsync(DbConnection conexion, AccesoApi acceso, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, AccesoApi.ColumnaFecha, acceso.Fecha);
        AgregarParametro(parametros, AccesoApi.ColumnaUsuario, acceso.Usuario);
        AgregarParametro(parametros, AccesoApi.ColumnaRol, acceso.Rol);
        AgregarParametro(parametros, AccesoApi.ColumnaMetodo, acceso.Metodo);
        AgregarParametro(parametros, AccesoApi.ColumnaRuta, acceso.Ruta);
        AgregarParametro(parametros, AccesoApi.ColumnaCodigoRespuesta, acceso.CodigoRespuesta);
        AgregarParametro(parametros, AccesoApi.ColumnaIp, acceso.Ip);
        await conexion.ExecuteAsync(new CommandDefinition(Insertar, parametros, cancellationToken: cancelacion));
    }

    public async Task<List<AccesoApi>> ConsultarAsync(DbConnection conexion, RangoAccesos rango, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, AccesoApi.ColumnaFecha with { Nombre = Desde }, rango.Desde);
        AgregarParametro(parametros, AccesoApi.ColumnaFecha with { Nombre = Hasta }, rango.Hasta);
        return (await conexion.QueryAsync<AccesoApi>(new CommandDefinition(Consulta, parametros, cancellationToken: cancelacion))).ToList();
    }
}
