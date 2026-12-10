using Microsoft.Extensions.DependencyInjection;

namespace Quirofano.Api.Infraestructura;

public static class DependencyContainer
{
    public static IServiceCollection AddInfraestructuraServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
