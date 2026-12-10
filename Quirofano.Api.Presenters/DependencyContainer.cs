using Microsoft.Extensions.DependencyInjection;

namespace Quirofano.Api.Presenters;

public static class DependencyContainer
{
    public static IServiceCollection AddPresentersServices(this IServiceCollection services)
    {
        services.AddMediatR(configuracion =>
            configuracion.RegisterServicesFromAssembly(typeof(DependencyContainer).Assembly));
        return services;
    }
}
