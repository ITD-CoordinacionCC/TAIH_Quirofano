using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>
/// Lo que la Web hace con la respuesta de Seguridad: arma la sesión con los datos del
/// access_token, que es el que trae rol y el que la API valida en cada llamada.
/// </summary>
public static class SesionSso
{
    private const string SinAcceso = "La cuenta no tiene ningún rol de Quirófano.";

    /// <summary>La sesión de la Web; null si el token no trae ningún rol de Quirófano.</summary>
    public static ClaimsPrincipal? Crear(string accessToken, string? nombre)
    {
        var token = new JsonWebToken(accessToken);
        var roles = token.Claims
            .Where(claim => claim.Type == Constantes.ClaimRol
                && claim.Value.StartsWith(Constantes.PrefijoRolPersonal, StringComparison.Ordinal))
            .Select(claim => new Claim(Constantes.ClaimRol, claim.Value))
            .ToList();
        if (roles.Count == 0)
        {
            return null;
        }

        var identidad = new ClaimsIdentity(
            roles, CookieAuthenticationDefaults.AuthenticationScheme, Constantes.ClaimNombre, Constantes.ClaimRol);
        identidad.AddClaim(new Claim(Constantes.ClaimUsuario, token.Subject));
        identidad.AddClaim(new Claim(Constantes.ClaimNombre, nombre ?? token.Subject));
        if (token.TryGetClaim(Constantes.ClaimPersonal, out var personal))
        {
            identidad.AddClaim(new Claim(Constantes.ClaimPersonal, personal.Value));
        }

        return new ClaimsPrincipal(identidad);
    }

    /// <summary>La sesión dura lo que el access_token.</summary>
    public static DateTimeOffset Vencimiento(string accessToken) =>
        new(new JsonWebToken(accessToken).ValidTo, TimeSpan.Zero);

    public static OpenIdConnectEvents Eventos() => new()
    {
        OnTokenValidated = contexto =>
        {
            var accessToken = contexto.TokenEndpointResponse!.AccessToken;
            var usuario = Crear(accessToken, contexto.Principal!.FindFirst(Constantes.ClaimNombre)?.Value);
            if (usuario is null)
            {
                contexto.Fail(SinAcceso);
                return Task.CompletedTask;
            }

            contexto.Principal = usuario;
            contexto.Properties!.ExpiresUtc = Vencimiento(accessToken);
            return Task.CompletedTask;
        },
        OnRemoteFailure = contexto =>
        {
            contexto.Response.Redirect(Constantes.PaginaSesion);
            contexto.HandleResponse();
            return Task.CompletedTask;
        },
        // Seguridad acepta client_id en lugar de id_token_hint: así ningún token viaja en la URL.
        OnRedirectToIdentityProviderForSignOut = contexto =>
        {
            contexto.ProtocolMessage.IdTokenHint = null;
            contexto.ProtocolMessage.ClientId = contexto.Options.ClientId;
            return Task.CompletedTask;
        },
    };
}
