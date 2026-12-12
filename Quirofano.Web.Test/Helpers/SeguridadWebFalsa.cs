using System.Buffers.Text;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Models;
using Quirofano.Web.Services;
using Quirofano.Web.Test.BaseDatos;

namespace Quirofano.Web.Test.Helpers;

/// <summary>
/// Seguridad Informática para las pruebas de la Web: nunca se llama a la de verdad. El OIDC usa
/// una configuración fija y este canal en lugar de /connect/token.
/// </summary>
public sealed class SeguridadWebFalsa : HttpMessageHandler
{
    public const string Url = "https://seguridad.pruebas";
    private const string Emisor = "hospital-seguridad";

    public static void Configurar(IServiceCollection servicios)
    {
        servicios.AddAuthentication().AddScheme<AuthenticationSchemeOptions, EsquemaPrueba>(nameof(EsquemaPrueba), _ => { });
        servicios.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, opciones =>
        {
            var configuracion = new OpenIdConnectConfiguration
            {
                Issuer = Emisor,
                AuthorizationEndpoint = Url + "/connect/authorize",
                TokenEndpoint = Url + "/connect/token",
                EndSessionEndpoint = Url + "/connect/logout",
            };
            configuracion.SigningKeys.Add(TokenSeguridad.LlavePublica);
            opciones.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuracion);
            opciones.Backchannel = new HttpClient(new SeguridadWebFalsa());
            // Las cookies del regreso las descarta el cliente si caducan según el reloj fijo.
            opciones.TimeProvider = TimeProvider.System;
            // Los tokens de prueba llevan la hora fija de las pruebas, no la real.
            opciones.TokenValidationParameters.LifetimeValidator = (_, _, _, _) => true;
        });
    }

    /// <summary>El access_token de un usuario de prueba, como lo daría Seguridad.</summary>
    public static string AccessToken(string usuario)
    {
        var (rol, modulo) = CuentasWebPrueba.Roles[usuario];
        var personal = rol == "SERVICIO" ? null : TokenSeguridad.Personal(usuario);
        return new TokenSeguridad { Sujeto = usuario, Rol = rol, Modulo = modulo, PersonalUuid = personal }.Firmar();
    }

    /// <summary>El código de autorización de las pruebas: quién entra y el nonce que pidió la Web.</summary>
    public static string Codigo(string usuario, string nonce) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes($"{usuario}|{nonce}"));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var formulario = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
        if (formulario["client_secret"] != TokenSeguridad.SecretoCliente || formulario["code_verifier"].Count == 0)
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        var datos = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(formulario["code"].ToString())).Split('|');
        var idToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emisor,
            Audience = TokenSeguridad.ClientId,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = datos[0],
                ["preferred_username"] = datos[0],
                ["nonce"] = datos[1],
            },
            SigningCredentials = new SigningCredentials(TokenSeguridad.LlavePublica, SecurityAlgorithms.RsaSha256),
        });
        var cuerpo = JsonSerializer.Serialize(new
        {
            access_token = AccessToken(datos[0]), id_token = idToken, token_type = "Bearer", expires_in = 3600,
        });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };
    }
}

/// <summary>
/// El esquema de autenticación de prueba: en /pruebas/entrar abre la sesión de la Web con un
/// access_token firmado con la llave de prueba, sin pasar por el inicio de sesión de Seguridad.
/// </summary>
public sealed class EsquemaPrueba(IOptionsMonitor<AuthenticationSchemeOptions> opciones, ILoggerFactory registro, UrlEncoder codificador)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, registro, codificador), IAuthenticationRequestHandler
{
    public const string Ruta = "/pruebas/entrar";

    public async Task<bool> HandleRequestAsync()
    {
        if (Request.Path != Ruta)
        {
            return false;
        }

        var usuario = Request.Query["usuario"].ToString();
        var accessToken = SeguridadWebFalsa.AccessToken(usuario);
        var propiedades = new AuthenticationProperties { ExpiresUtc = SesionSso.Vencimiento(accessToken) };
        propiedades.StoreTokens([new AuthenticationToken { Name = Constantes.NombreTokenApi, Value = accessToken }]);
        ClaimsPrincipal sesion = SesionSso.Crear(accessToken, usuario)!;
        await Context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, sesion, propiedades);
        Response.Redirect(Constantes.RutaInicio);
        return true;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
}
