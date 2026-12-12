using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Commands.RegistrarAcceso;

namespace Quirofano.Api;

public static class DependencyContainer
{
    public const string RutaSalud = "/salud";
    private const string EsquemaSwagger = "Bearer";
    private const string CampoClientId = "client_id";
    private const string PrefijoIp = "ip:";
    private const string PrefijoUsuario = "usuario:";
    private const string PrefijoCuenta = "|cuenta:";
    private const string EsquemaPorEmisor = "PorEmisor";
    private const string EsquemaLlaveComun = "LlaveComun";
    private const string EsquemaSeguridad = "Seguridad";
    private const string PrefijoBearer = "Bearer ";
    private const string RutaExterna = "/api/externa";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddControllers().ConfigureApiBehaviorOptions(opciones =>
            opciones.InvalidModelStateResponseFactory = contexto => new BadRequestObjectResult(RespuestasError.Crear(
                contexto.HttpContext, StatusCodes.Status400BadRequest, CodigosError.SolicitudInvalida, Mensajes.SolicitudInvalida)));
        services.AddHealthChecks();
        services.AddAutenticacion();
        services.AddAutorizacion();
        services.AddOptions<OpcionesProgramaSinToken>()
            .Configure<IConfiguration>((opciones, valores) => opciones.Activo =
                string.Equals(valores[OpcionesProgramaSinToken.Variable], bool.TrueString, StringComparison.OrdinalIgnoreCase));
        services.AddLimitePeticiones(configuracion);
        services.Configure<OpcionesFormatoErrores>(opciones =>
            opciones.Modulos = configuracion.GetSection(OpcionesFormatoErrores.Seccion).Get<List<string>>() ?? []);
        services.AddDocumentacion();
        return services;
    }

    /// <summary>
    /// Los tokens propios (POST api/auth/token) valen en toda la API. Los de la llave común, solo en
    /// la API externa (ver <see cref="OpcionesLlaveComun"/>).
    /// </summary>
    private static void AddAutenticacion(this IServiceCollection services)
    {
        services.AddAuthentication(EsquemaPorEmisor)
            .AddPolicyScheme(EsquemaPorEmisor, null, opciones => opciones.ForwardDefaultSelector = ElegirEsquema)
            .AddJwtBearer()
            .AddJwtBearer(EsquemaSeguridad, _ => { })
            .AddJwtBearer(EsquemaLlaveComun, _ => { });
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>, TimeProvider>((opciones, jwt, reloj) =>
            {
                ConfigurarToken(opciones, new FirmaEsperada(jwt.Value.Emisor, jwt.Value.Audiencia, jwt.Value.Llave), reloj);
                opciones.Events = Respuestas();
            });
        services.AddOptions<JwtBearerOptions>(EsquemaSeguridad)
            .Configure<IOptions<OpcionesSeguridad>, TimeProvider>((opciones, seguridad, reloj) =>
                ConfigurarSeguridad(opciones, seguridad.Value, reloj));
        services.AddOptions<JwtBearerOptions>(EsquemaLlaveComun)
            .Configure<IOptions<OpcionesLlaveComun>, TimeProvider>((opciones, comun, reloj) =>
            {
                ConfigurarToken(opciones, new FirmaEsperada(comun.Value.Emisor, comun.Value.Audiencia, comun.Value.Llave), reloj);
                opciones.Events = Respuestas();
                opciones.Events.OnTokenValidated = contexto =>
                {
                    contexto.Principal = IdentidadDeLlaveComun(contexto, comun.Value.Modulos);
                    return Task.CompletedTask;
                };
            });
    }

    /// <summary>
    /// El esquema de la llave común solo se usa si está encendido, la ruta es de la API externa y
    /// el token dice venir de su emisor; ahí se comprueba la firma. Todo lo demás va con el propio.
    /// </summary>
    private static string ElegirEsquema(HttpContext contexto)
    {
        if (EsDeSeguridad(contexto))
        {
            return EsquemaSeguridad;
        }

        var comun = contexto.RequestServices.GetRequiredService<IOptions<OpcionesLlaveComun>>().Value;
        return comun.Activa && contexto.Request.Path.StartsWithSegments(RutaExterna) && Emisor(contexto) == comun.Emisor
            ? EsquemaLlaveComun
            : JwtBearerDefaults.AuthenticationScheme;
    }

    /// <summary>
    /// Un token RS256 con el emisor de Seguridad. La llave común usa el mismo emisor, pero firma
    /// con HS256.
    /// </summary>
    private static bool EsDeSeguridad(HttpContext contexto) =>
        Leer(contexto) is { Issuer: ContratoSeguridad.Emisor, Alg: SecurityAlgorithms.RsaSha256 };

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

    /// <summary>El emisor que declara el token, sin validar todavía; null si no hay un token legible.</summary>
    private static string? Emisor(HttpContext contexto) => Leer(contexto)?.Issuer;

    /// <summary>El token sin validar; null si no hay uno legible.</summary>
    private static JsonWebToken? Leer(HttpContext contexto)
    {
        var encabezado = $"{contexto.Request.Headers.Authorization}";
        var token = encabezado.StartsWith(PrefijoBearer, StringComparison.OrdinalIgnoreCase)
            ? encabezado[PrefijoBearer.Length..].Trim()
            : string.Empty;
        var manejador = new JsonWebTokenHandler();
        return manejador.CanReadToken(token) ? Leer(manejador, token) : null;
    }

    /// <summary>
    /// CanReadToken solo revisa la forma: leer el contenido todavía puede fallar. Entonces regresa
    /// null, y el esquema propio rechaza el token con 401.
    /// </summary>
    private static JsonWebToken? Leer(JsonWebTokenHandler manejador, string token)
    {
        try
        {
            return manejador.ReadJsonWebToken(token);
        }
        catch (Exception error) when (error is ArgumentException or SecurityTokenException)
        {
            return null;
        }
    }

    /// <summary>
    /// La identidad de un token de la llave común se arma de nuevo, y del token solo toma el sub.
    /// Recibe el rol SERVICIO y su módulo si trae ese rol y un solo claim de módulo, escrito como
    /// sea, con un módulo de ModulosLlaveComun; si no, queda sin rol y ninguna política la deja
    /// pasar (403). Ningún otro claim llega a los permisos ni a la bitácora: las políticas comparan
    /// los nombres sin distinguir mayúsculas y el lector del token sí las distingue.
    /// </summary>
    private static ClaimsPrincipal IdentidadDeLlaveComun(TokenValidatedContext contexto, List<string> modulos)
    {
        var delToken = contexto.Principal!.Claims.ToList();
        var claims = delToken.Where(c => c.Type == JwtRegisteredClaimNames.Sub).Take(1).ToList();
        var suModulo = delToken.Where(c => string.Equals(c.Type, Claims.Modulo, StringComparison.OrdinalIgnoreCase)).ToList();
        var esServicio = delToken.Exists(c => c.Type == Claims.Rol && c.Value == Roles.Servicio);
        if (esServicio && suModulo is [var unico] && modulos.Contains(unico.Value))
        {
            claims.Add(new Claim(Claims.Rol, Roles.Servicio));
            claims.Add(new Claim(Claims.Modulo, unico.Value));
        }

        return new ClaimsPrincipal(
            new ClaimsIdentity(claims, contexto.Scheme.Name, JwtRegisteredClaimNames.Sub, Claims.Rol));
    }

    private static void ConfigurarToken(JwtBearerOptions opciones, FirmaEsperada firma, TimeProvider reloj)
    {
        opciones.MapInboundClaims = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = firma.Emisor,
            ValidAudience = firma.Audiencia,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(firma.Llave)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = Claims.Rol,
            LifetimeValidator = (desde, hasta, _, _) => EstaVigente(desde, hasta, reloj.GetUtcNow().UtcDateTime),
        };
    }

    /// <summary>401 y 403 con el formato de errores, iguales para los dos esquemas.</summary>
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

    private sealed record FirmaEsperada(string Emisor, string Audiencia, string Llave);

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

    /// <summary>
    /// Las cuentas de servicio de los módulos que consultan el programa y, mientras esté encendido
    /// <see cref="ProgramaSinToken"/>, las peticiones sin token.
    /// </summary>
    /// <summary>El personal entra con su rol y su personalUuid, que queda como responsable.</summary>
    private static void Persona(AuthorizationPolicyBuilder politica, IEnumerable<string> roles) =>
        politica.RequireRole(roles).RequireAssertion(contexto => contexto.User.TienePersonalUuid());

    private static bool PuedeConsultarPrograma(AuthorizationHandlerContext contexto) =>
        EsModuloQueConsultaElPrograma(contexto.User)
        || (contexto.Resource is HttpContext peticion && ProgramaSinToken.Aplica(peticion));

    private static bool EsModuloQueConsultaElPrograma(ClaimsPrincipal usuario) =>
        usuario.IsInRole(Roles.Servicio)
        && ProgramaQuirurgico.ModulosQueConsultan.Exists(modulo => usuario.HasClaim(Claims.Modulo, modulo));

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
            opciones.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
                    Particion(contexto, ClaveGeneral(contexto), limites => limites.General)),
                PartitionedRateLimiter.Create<HttpContext, string>(TopeTokenPorIp));
            opciones.AddPolicy(Politicas.LimiteToken, contexto =>
                Particion(contexto, ClaveToken(contexto), limites => limites.Token));
        });
    }

    /// <summary>
    /// REC-003: registra en la bitácora de accesos cada petición con el código con que se
    /// respondió, también las rechazadas: sin token o con token inválido (401), sin permiso (403),
    /// por el rate limiter (429) y los logins fallidos. Va antes de la autenticación, así que al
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
                        contexto.User.RolPropio(),
                        contexto.Request.Method,
                        $"{contexto.Request.Path}",
                        codigo,
                        contexto.Connection.RemoteIpAddress?.ToString()),
                    CancellationToken.None);
            }
        });

    /// <summary>
    /// Lee el formulario de POST api/auth/token antes del rate limiter, para que la partición
    /// por client_id no lea el cuerpo de forma síncrona. Va después de UseRouting. El endpoint
    /// solo se selecciona con un formulario ([Consumes]), así que el cuerpo siempre lo es.
    /// </summary>
    public static IApplicationBuilder UseLecturaFormularioToken(this IApplicationBuilder app) =>
        app.Use(async (contexto, siguiente) =>
        {
            if (EsEndpointToken(contexto))
            {
                await contexto.Request.ReadFormAsync(contexto.RequestAborted);
            }

            await siguiente(contexto);
        });

    private static bool EsEndpointToken(HttpContext contexto) =>
        contexto.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == Politicas.LimiteToken;

    /// <summary>
    /// Tope total de POST api/auth/token por IP, más alto que el de cada cuenta: impide probar
    /// muchas cuentas distintas desde una sola IP. El resto de las rutas no tiene este tope.
    /// </summary>
    private static RateLimitPartition<string> TopeTokenPorIp(HttpContext contexto) =>
        EsEndpointToken(contexto)
            ? Particion(contexto, PrefijoIp + contexto.Connection.RemoteIpAddress, limites => limites.TokenPorIp)
            : RateLimitPartition.GetNoLimiter(string.Empty);

    /// <summary>Con token, cada usuario tiene su propio límite; sin token, cada IP.</summary>
    private static string ClaveGeneral(HttpContext contexto) =>
        contexto.User.Identity is { IsAuthenticated: true } identidad
            ? PrefijoUsuario + identidad.Name
            : PrefijoIp + contexto.Connection.RemoteIpAddress;

    /// <summary>
    /// Cada cuenta tiene su límite por IP: frena la fuerza bruta sobre una cuenta sin que los
    /// usuarios que llegan por la misma IP (todos los de la Web) se bloqueen entre sí.
    /// </summary>
    private static string ClaveToken(HttpContext contexto)
    {
        var clientId = $"{contexto.Request.Form[CampoClientId]}";
        var cuenta = clientId[..Math.Min(clientId.Length, Cuenta.ColumnaClientId.Tamano)];
        return $"{PrefijoIp}{contexto.Connection.RemoteIpAddress}{PrefijoCuenta}{cuenta}";
    }

    private static RateLimitPartition<string> Particion(
        HttpContext contexto, string clave, Func<OpcionesLimitePeticiones, LimiteVentana> elegirLimite)
    {
        var limite = elegirLimite(
            contexto.RequestServices.GetRequiredService<IOptions<OpcionesLimitePeticiones>>().Value);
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
                Description = "Token de POST api/auth/token.",
            });
            opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(EsquemaSwagger, documento)] = [],
            });
        });
}
