using System.Threading.RateLimiting;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Commands.RegistrarAcceso;

namespace Quirofano.Api;

public static class DependencyContainer
{
    public const string RutaSalud = "/salud";
    private const string EsquemaSwagger = "Bearer";
    private const string PrefijoIp = "ip:";
    private const string PrefijoUsuario = "usuario:";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddControllers().ConfigureApiBehaviorOptions(opciones =>
            opciones.InvalidModelStateResponseFactory = contexto => new BadRequestObjectResult(RespuestasError.Crear(
                contexto.HttpContext, StatusCodes.Status400BadRequest, CodigosError.SolicitudInvalida, Mensajes.SolicitudInvalida)));
        services.AddHealthChecks();
        services.AddAutenticacion();
        services.AddAutorizacion();
        services.AddLimitePeticiones(configuracion);
        services.Configure<OpcionesFormatoErrores>(opciones =>
            opciones.Modulos = configuracion.GetSection(OpcionesFormatoErrores.Seccion).Get<List<string>>() ?? []);
        services.AddDocumentacion();
        return services;
    }

    /// <summary>Solo valen los tokens de Seguridad Informática.</summary>
    private static void AddAutenticacion(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesSeguridad>, TimeProvider>((opciones, seguridad, reloj) =>
                ConfigurarSeguridad(opciones, seguridad.Value, reloj));
    }

    /// <summary>
    /// El contrato de Seguridad (v1.3, sección 3.1). Las llaves públicas se descargan de su
    /// Authority y se guardan en caché.
    /// </summary>
    private static void ConfigurarSeguridad(JwtBearerOptions opciones, OpcionesSeguridad seguridad, TimeProvider reloj)
    {
        opciones.Authority = seguridad.Url;
        opciones.Audience = ContratoSeguridad.Audiencia;
        opciones.RequireHttpsMetadata = seguridad.RequiereHttps;
        opciones.MapInboundClaims = false;
        var validacion = opciones.TokenValidationParameters;
        validacion.ValidIssuer = ContratoSeguridad.Emisor;
        validacion.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
        validacion.RoleClaimType = Claims.Rol;
        validacion.NameClaimType = JwtRegisteredClaimNames.Sub;
        validacion.ClockSkew = TimeSpan.FromSeconds(ContratoSeguridad.ToleranciaRelojSegundos);
        validacion.LifetimeValidator = (desde, hasta, _, parametros) =>
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            return EstaVigente(desde - parametros.ClockSkew, hasta + parametros.ClockSkew, ahora);
        };
        opciones.Events = Respuestas();
    }

    /// <summary>401 y 403 con el formato de errores.</summary>
    private static JwtBearerEvents Respuestas() => new()
    {
        OnChallenge = async contexto =>
        {
            contexto.HandleResponse();
            contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await contexto.Response.WriteAsJsonAsync(RespuestasError.Crear(
                StatusCodes.Status401Unauthorized, CodigosError.TokenRequerido, Mensajes.SinToken));
        },
        OnForbidden = async contexto =>
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            await contexto.Response.WriteAsJsonAsync(RespuestasError.Crear(
                contexto.HttpContext, StatusCodes.Status403Forbidden, CodigosError.SinPermiso, Mensajes.SinPermiso));
        },
    };

    private static bool EstaVigente(DateTime? desde, DateTime? hasta, DateTime ahora) =>
        desde.GetValueOrDefault(DateTime.MaxValue) <= ahora && ahora < hasta.GetValueOrDefault(DateTime.MinValue);

    private static void AddAutorizacion(this IServiceCollection services) =>
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Politicas.Interna, politica => Persona(politica, Roles.Personal))
            .AddPolicy(Politicas.Externa, politica => politica.RequireRole(Roles.Servicio))
            .AddPolicy(Politicas.AdministrarSalas, politica => Persona(politica, Roles.AdministranSalas))
            .AddPolicy(Politicas.GestionarSolicitudes, politica => Persona(politica, Roles.GestionanSolicitudes))
            .AddPolicy(Politicas.ProgramarCirugias, politica => Persona(politica, Roles.ProgramanCirugias))
            .AddPolicy(Politicas.AplicarCirugiaSegura, politica => Persona(politica, Roles.AplicanCirugiaSegura))
            .AddPolicy(Politicas.AsignarEquipo, politica => Persona(politica, Roles.AsignanEquipo))
            .AddPolicy(Politicas.ConsultarVerificacion, politica => Persona(politica, Roles.ConsultanVerificacion))
            .AddPolicy(Politicas.RealizarVerificacion, politica => Persona(politica, Roles.RealizanVerificacion))
            .AddPolicy(Politicas.EntregarPaciente, politica => Persona(politica, Roles.EntreganPaciente))
            .AddPolicy(Politicas.RegistrarAnestesia, politica => Persona(politica, Roles.RegistranAnestesia))
            .AddPolicy(Politicas.RegistrarNotaPostoperatoria, politica => Persona(politica, Roles.RegistranNotaPostoperatoria))
            .AddPolicy(Politicas.ModificarProgramacion, politica => Persona(politica, Roles.ModificanProgramacion))
            .AddPolicy(Politicas.PedirSangre, politica => Persona(politica, Roles.PidenSangre))
            .AddPolicy(Politicas.PedirEstudiosImagen, politica => Persona(politica, Roles.PidenEstudiosImagen))
            .AddPolicy(Politicas.RegistrarConsumos, politica => Persona(politica, Roles.RegistranConsumos))
            .AddPolicy(Politicas.RegistrarBitacora, politica => Persona(politica, Roles.RegistranBitacora))
            .AddPolicy(Politicas.PedirReposicion, politica => Persona(politica, Roles.PidenReposicion))
            .AddPolicy(Politicas.PedirMedicamentos, politica => Persona(politica, Roles.PidenMedicamentos))
            .AddPolicy(Politicas.RegistrarIncidencias, politica => Persona(politica, Roles.RegistranIncidencias))
            .AddPolicy(Politicas.ConsultarPrograma, politica => politica.RequireAssertion(PuedeConsultarPrograma))
            .AddPolicy(Politicas.EnviarSolicitudes, politica =>
                politica.RequireRole(Roles.Servicio).RequireClaim(Claims.Modulo, Solicitudes.ModulosOrigen))
            .AddPolicy(Politicas.ConsultarAccesos, politica =>
                politica.RequireRole(Roles.Servicio).RequireClaim(Claims.Modulo, BitacoraAccesos.ModuloSeguridad));

    /// <summary>El personal entra con su rol y su personalUuid, que queda como responsable.</summary>
    private static void Persona(AuthorizationPolicyBuilder politica, IEnumerable<string> roles) =>
        politica.RequireRole(roles).RequireAssertion(contexto => contexto.User.TienePersonalUuid());

    /// <summary>Las cuentas de servicio de los módulos que consultan el programa.</summary>
    private static bool PuedeConsultarPrograma(AuthorizationHandlerContext contexto) =>
        contexto.User.IsInRole(Roles.Servicio)
        && ProgramaQuirurgico.ModulosQueConsultan.Exists(modulo => contexto.User.HasClaim(Claims.Modulo, modulo));

    private static void AddLimitePeticiones(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<OpcionesLimitePeticiones>(configuracion.GetSection(OpcionesLimitePeticiones.Seccion));
        services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.OnRejected = async (contexto, cancelacion) =>
                await contexto.HttpContext.Response.WriteAsJsonAsync(
                    RespuestasError.Crear(
                        contexto.HttpContext,
                        StatusCodes.Status429TooManyRequests,
                        CodigosError.DemasiadasPeticiones,
                        Mensajes.DemasiadasPeticiones),
                    cancelacion);
            opciones.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
                Particion(contexto, ClaveGeneral(contexto)));
        });
    }

    /// <summary>
    /// REC-003: registra en la bitácora de accesos cada petición con el código con que se
    /// respondió, también las rechazadas: sin token o con token inválido (401), sin permiso (403)
    /// y por el rate limiter (429). Va antes de la autenticación, así que al
    /// registrar ya sabe si el token era válido: si no, usuario y rol quedan en null. Si algo
    /// falla sin respuesta, se registra como 500. Solo guarda el método y la ruta, sin el query
    /// string ni el contenido.
    /// </summary>
    public static IApplicationBuilder UseBitacoraAccesos(this IApplicationBuilder app) =>
        app.Use(async (contexto, siguiente) =>
        {
            var codigo = StatusCodes.Status500InternalServerError;
            try
            {
                await siguiente(contexto);
                codigo = contexto.Response.StatusCode;
            }
            finally
            {
                await contexto.RequestServices.GetRequiredService<ISender>().Send(
                    new RegistrarAccesoCommand(
                        contexto.User.Identity?.Name,
                        contexto.User.RolesDeQuirofano(),
                        contexto.Request.Method,
                        $"{contexto.Request.Path}",
                        codigo,
                        contexto.Connection.RemoteIpAddress?.ToString()),
                    CancellationToken.None);
            }
        });

    /// <summary>Con token, cada usuario tiene su propio límite; sin token, cada IP.</summary>
    private static string ClaveGeneral(HttpContext contexto) =>
        contexto.User.Identity is { IsAuthenticated: true } identidad
            ? PrefijoUsuario + identidad.Name
            : PrefijoIp + contexto.Connection.RemoteIpAddress;

    private static RateLimitPartition<string> Particion(HttpContext contexto, string clave)
    {
        var limite = contexto.RequestServices.GetRequiredService<IOptions<OpcionesLimitePeticiones>>().Value.General;
        return RateLimitPartition.GetFixedWindowLimiter(
            clave,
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
                Description = "access_token de Seguridad Informática.",
            });
            opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(EsquemaSwagger, documento)] = [],
            });
        });
}
