namespace Quirofano.Api;

public static class DependencyContainer
{
    public const string RutaSalud = "/salud";

    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddHealthChecks();
        return services;
    }
}
