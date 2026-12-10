namespace Quirofano.Api;

public static class DependencyContainer
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        return services;
    }
}
