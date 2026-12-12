using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web;

public static class DependencyContainer
{
    /// <summary>{0} es el origen de Seguridad: cerrar sesión es un formulario que termina allá.</summary>
    private const string PoliticaContenido =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; " +
        "form-action 'self' {0}; frame-ancestors 'none'";

    public static IServiceCollection AddWebServices(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddRazorPages(opciones =>
        {
            opciones.Conventions.AuthorizeFolder("/");
            opciones.Conventions.AllowAnonymousToPage(Constantes.PaginaSesion);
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

    public static IApplicationBuilder UseEncabezadosSeguridad(this IApplicationBuilder app)
    {
        var seguridad = app.ApplicationServices.GetRequiredService<IOptions<OpcionesSeguridad>>().Value;
        var politica = string.Format(
            CultureInfo.InvariantCulture, PoliticaContenido, new Uri(seguridad.Url).GetLeftPart(UriPartial.Authority));
        return app.Use(async (contexto, siguiente) =>
        {
            contexto.Response.Headers.ContentSecurityPolicy = politica;
            contexto.Response.Headers.XContentTypeOptions = "nosniff";
            await siguiente(contexto);
        });
    }

    private static void AddSesion(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<OpcionesSesion>(configuracion.GetSection(OpcionesSesion.Seccion));
        services.AddOptions<OpcionesSeguridad>()
            .Bind(configuracion.GetSection(OpcionesSeguridad.Seccion))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Seguridad:Url (QX_SEGURIDAD_URL) debe ser una URL absoluta.")
            .Validate(o => o.ClientId.Length > 0 && o.ClientSecret.Length > 0,
                "Faltan Seguridad:ClientId (QX_SEGURIDAD_CLIENT_ID) o Seguridad:ClientSecret (QX_SEGURIDAD_CLIENT_SECRET).")
            .ValidateOnStart();
        services.AddAuthentication(opciones =>
            {
                opciones.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                opciones.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddOpenIdConnect();
        services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesSeguridad>, IOptions<OpcionesSesion>>((opciones, seguridad, sesion) =>
                ConfigurarSso(opciones, seguridad.Value, SecureSegun(sesion.Value)));
        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<TimeProvider, IOptions<OpcionesSesion>>((opciones, reloj, sesion) =>
            {
                opciones.TimeProvider = reloj;
                opciones.SlidingExpiration = false;
                opciones.Cookie.Name = Constantes.CookieSesion;
                opciones.Cookie.HttpOnly = true;
                opciones.Cookie.SecurePolicy = SecureSegun(sesion.Value);
                // Lax y no Strict: al volver de Seguridad la navegación viene de otro sitio (v1.3, 11.4).
                opciones.Cookie.SameSite = SameSiteMode.Lax;
            });
    }

    private static CookieSecurePolicy SecureSegun(OpcionesSesion sesion) =>
        sesion.CookieSoloHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;

    /// <summary>Authorization Code con PKCE, como aplicación confidencial (v1.3, 11.6).</summary>
    private static void ConfigurarSso(OpenIdConnectOptions opciones, OpcionesSeguridad seguridad, CookieSecurePolicy secure)
    {
        opciones.Authority = seguridad.Url;
        opciones.ClientId = seguridad.ClientId;
        opciones.ClientSecret = seguridad.ClientSecret;
        opciones.RequireHttpsMetadata = seguridad.RequiereHttps;
        opciones.ResponseType = OpenIdConnectResponseType.Code;
        opciones.ResponseMode = OpenIdConnectResponseMode.Query;
        opciones.UsePkce = true;
        opciones.Scope.Clear();
        opciones.Scope.Add(OpenIdConnectScope.OpenId);
        opciones.CallbackPath = "/signin-oidc";
        opciones.SignedOutCallbackPath = "/signout-callback-oidc";
        opciones.SaveTokens = true;
        opciones.MapInboundClaims = false;
        opciones.TokenValidationParameters.NameClaimType = Constantes.ClaimNombre;
        // Con la respuesta en la URL basta Lax; None exigiría Secure y fallaría por HTTP.
        foreach (var cookie in new List<CookieBuilder> { opciones.NonceCookie, opciones.CorrelationCookie })
        {
            cookie.SameSite = SameSiteMode.Lax;
            cookie.SecurePolicy = secure;
        }

        opciones.Events = SesionSso.Eventos();
    }

    private static void AddClientesApi(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<OpcionesApi>()
            .Bind(configuracion.GetSection(OpcionesApi.Seccion))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Api:Url debe ser una URL absoluta.")
            .ValidateOnStart();
        services.AddHttpContextAccessor();
        services.AddTransient<TokenApiHandler>();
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
