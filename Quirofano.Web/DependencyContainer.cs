namespace Quirofano.Web;

public static class DependencyContainer
{
    public const string RutaSalud = "/salud";

    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddRazorPages();
        services.AddHealthChecks();
        return services;
    }
}
