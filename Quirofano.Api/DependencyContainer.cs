using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api;

public static class DependencyContainer
{
    public const string RutaSalud = "/salud";
    private const string EsquemaSwagger = "Bearer";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddControllers();
        services.AddHealthChecks();
        services.AddAutenticacion();
        services.AddAutorizacion();
        services.AddLimitePeticiones(configuracion);
        services.AddDocumentacion();
        return services;
    }

    private static void AddAutenticacion(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>, TimeProvider>((opciones, jwt, reloj) =>
            {
                opciones.MapInboundClaims = false;
                opciones.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Emisor,
                    ValidAudience = jwt.Value.Audiencia,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.Llave)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = Claims.Rol,
                    LifetimeValidator = (desde, hasta, _, _) => EstaVigente(desde, hasta, reloj.GetUtcNow().UtcDateTime),
                };
                opciones.Events = new JwtBearerEvents
                {
                    OnChallenge = async contexto =>
                    {
                        contexto.HandleResponse();
                        contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await contexto.Response.WriteAsJsonAsync(new ErroresResponse([Mensajes.SinToken]));
                    },
                };
            });
    }

    private static bool EstaVigente(DateTime? desde, DateTime? hasta, DateTime ahora) =>
        desde.GetValueOrDefault(DateTime.MaxValue) <= ahora && ahora < hasta.GetValueOrDefault(DateTime.MinValue);

    private static void AddAutorizacion(this IServiceCollection services) =>
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Politicas.Interna, politica => politica.RequireRole(Roles.Personal))
            .AddPolicy(Politicas.Externa, politica => politica.RequireRole(Roles.Servicio));

    private static void AddLimitePeticiones(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<OpcionesLimitePeticiones>(configuracion.GetSection(OpcionesLimitePeticiones.Seccion));
        services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.OnRejected = async (contexto, cancelacion) =>
                await contexto.HttpContext.Response.WriteAsJsonAsync(
                    new ErroresResponse([Mensajes.DemasiadasPeticiones]), cancelacion);
            opciones.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
                PorIp(contexto, limites => limites.General));
            opciones.AddPolicy(Politicas.LimiteToken, contexto => PorIp(contexto, limites => limites.Token));
        });
    }

    private static RateLimitPartition<string> PorIp(
        HttpContext contexto, Func<OpcionesLimitePeticiones, LimiteVentana> elegirLimite)
    {
        var limite = elegirLimite(
            contexto.RequestServices.GetRequiredService<IOptions<OpcionesLimitePeticiones>>().Value);
        return RateLimitPartition.GetFixedWindowLimiter(
            $"{contexto.Connection.RemoteIpAddress}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limite.Limite,
                Window = TimeSpan.FromSeconds(limite.VentanaSegundos),
                QueueLimit = 0,
            });
    }

    private static void AddDocumentacion(this IServiceCollection services) =>
        services.AddSwaggerGen(opciones =>
        {
            opciones.SwaggerDoc(DocumentosSwagger.Interna, new OpenApiInfo
            {
                Title = "Quirófano · API interna",
                Version = "v1",
            });
            opciones.SwaggerDoc(DocumentosSwagger.ExternaV1, new OpenApiInfo
            {
                Title = "Quirófano · API externa",
                Version = "v1",
            });
            opciones.AddSecurityDefinition(EsquemaSwagger, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token de POST api/auth/token.",
            });
            opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(EsquemaSwagger, documento)] = [],
            });
        });
}
