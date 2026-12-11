using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Quirofano.Api.Test.config;

/// <summary>
/// Factory para la bitácora de accesos (REC-003): cada caso manda sus peticiones desde su propia
/// IP, con el encabezado X-Prueba-Ip, para leer solo sus filas aunque las demás pruebas escriban
/// en la misma base a la misma hora. Hereda el límite bajo de POST api/auth/token, para el 429.
/// </summary>
public sealed class QuirofanoApiAccesosFactory : QuirofanoApiLimiteFactory
{
    public const string EncabezadoIp = "X-Prueba-Ip";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(servicios => servicios.AddTransient<IStartupFilter, IpDePrueba>());
    }

    /// <summary>
    /// Si la petición trae el encabezado, pone esa IP como la de quien la hace, antes de todo el
    /// pipeline. Sin él (como al pedir el token de otra cuenta), queda la IP del servidor de pruebas.
    /// </summary>
    private sealed class IpDePrueba : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> siguiente) => app =>
        {
            app.Use((contexto, resto) =>
            {
                if (IPAddress.TryParse(contexto.Request.Headers[EncabezadoIp].ToString(), out var ip))
                {
                    contexto.Connection.RemoteIpAddress = ip;
                }

                return resto(contexto);
            });
            siguiente(app);
        };
    }
}
