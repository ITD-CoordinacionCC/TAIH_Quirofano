using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web;

public static class DependencyContainer
{
    private const string PoliticaContenido =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; " +
        "form-action 'self'; frame-ancestors 'none'";

    public static IServiceCollection AddWebServices(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddRazorPages(opciones =>
        {
            opciones.Conventions.AuthorizeFolder("/");
            opciones.Conventions.AllowAnonymousToPage(Constantes.PaginaLogin);
            opciones.Conventions.AllowAnonymousToPage(Constantes.PaginaError);
        });
        services.AddHealthChecks();
        services.AddSingleton(TimeProvider.System);
        services.AddAntiforgery(opciones =>
        {
            // SameAsRequest: con Always, la validación lanza una excepción si la petición llega por HTTP
            // (el contenedor escucha en HTTP). La cookie de sesión es Secure según Sesion:CookieSoloHttps.
            opciones.Cookie.Name = Constantes.CookieAntifalsificacion;
            opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            opciones.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.AddSesion(configuracion);
        services.AddClientesApi(configuracion);
        return services;
    }

    public static IApplicationBuilder UseEncabezadosSeguridad(this IApplicationBuilder app) =>
        app.Use(async (contexto, siguiente) =>
        {
            contexto.Response.Headers.ContentSecurityPolicy = PoliticaContenido;
            contexto.Response.Headers.XContentTypeOptions = "nosniff";
            await siguiente(contexto);
        });

    private static void AddSesion(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<OpcionesSesion>(configuracion.GetSection(OpcionesSesion.Seccion));
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<TimeProvider, IOptions<OpcionesSesion>>((opciones, reloj, sesion) =>
            {
                opciones.TimeProvider = reloj;
                opciones.LoginPath = Constantes.PaginaLogin;
                opciones.SlidingExpiration = false;
                opciones.Cookie.Name = Constantes.CookieSesion;
                opciones.Cookie.HttpOnly = true;
                opciones.Cookie.SecurePolicy = sesion.Value.CookieSoloHttps
                    ? CookieSecurePolicy.Always
                    : CookieSecurePolicy.SameAsRequest;
                opciones.Cookie.SameSite = SameSiteMode.Strict;
            });
        services.AddScoped<SesionService>();
    }

    private static void AddClientesApi(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<OpcionesApi>()
            .Bind(configuracion.GetSection(OpcionesApi.Seccion))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Api:Url debe ser una URL absoluta.")
            .ValidateOnStart();
        services.AddHttpContextAccessor();
        services.AddTransient<TokenApiHandler>();
        services.AddHttpClient<AutenticacionService>(ConfigurarCliente);
        services.AddHttpClient<SalasService>(ConfigurarCliente).AddHttpMessageHandler<TokenApiHandler>();
        services.AddHttpClient<BitacoraService>(ConfigurarCliente).AddHttpMessageHandler<TokenApiHandler>();
        services.AddHttpClient<RequisicionesService>(ConfigurarCliente).AddHttpMessageHandler<TokenApiHandler>();
        services.AddHttpClient<SolicitudesService>(ConfigurarCliente).AddHttpMessageHandler<TokenApiHandler>();
        services.AddHttpClient<CirugiasService>(ConfigurarCliente).AddHttpMessageHandler<TokenApiHandler>();
    }

    private static void ConfigurarCliente(IServiceProvider proveedor, HttpClient cliente)
    {
        var api = proveedor.GetRequiredService<IOptions<OpcionesApi>>().Value;
        cliente.BaseAddress = new Uri(api.Url);
        cliente.Timeout = TimeSpan.FromSeconds(api.TimeoutSegundos);
    }
}
