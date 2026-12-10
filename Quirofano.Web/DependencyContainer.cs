namespace Quirofano.Web;

public static class DependencyContainer
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddRazorPages();
        return services;
    }
}
