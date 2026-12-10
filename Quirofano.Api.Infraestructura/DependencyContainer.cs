using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Context;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Infraestructura.services;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura;

public static class DependencyContainer
{
    public static IServiceCollection AddInfraestructuraServices(
        this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IConexiones, Conexiones>();
        services.AddScoped<ICuentasRepository, CuentasRepository>();
        services.AddScoped<ISalasRepository, SalasRepository>();
        services.AddScoped<ISolicitudesRepository, SolicitudesRepository>();
        services.AddSingleton<IHoraLocal, HoraLocal>();
        services.AddOptions<OpcionesHospital>()
            .Bind(configuracion.GetSection(OpcionesHospital.Seccion))
            .Validate(o => TimeZoneInfo.TryFindSystemTimeZoneById(o.ZonaHoraria, out _),
                "Hospital:ZonaHoraria debe ser una zona horaria válida, como America/Mexico_City.")
            .ValidateOnStart();
        services.AddSingleton<IGeneradorToken, GeneradorToken>();
        services.AddOptions<OpcionesJwt>()
            .Bind(configuracion.GetSection(OpcionesJwt.Seccion))
            .Validate(o => o.Llave.Length >= OpcionesJwt.LlaveLongitudMinima,
                $"Jwt:Llave debe tener al menos {OpcionesJwt.LlaveLongitudMinima} caracteres.")
            .ValidateOnStart();
        return services;
    }
}
