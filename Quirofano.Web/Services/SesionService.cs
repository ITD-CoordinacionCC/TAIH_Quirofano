using System.Buffers.Text;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>
/// Abre y cierra la sesión de la Web. El JWT que emitió la API viaja dentro de la cookie de
/// sesión (cifrada, HttpOnly, Secure y SameSite=Strict) para llamar después a /api/interna.
/// </summary>
public sealed class SesionService(TimeProvider reloj)
{
    public async Task<EstadoLogin> IniciarAsync(HttpContext contexto, TokenModel token)
    {
        var (usuario, rol) = LeerClaims(token.AccessToken);
        if (!rol.StartsWith(Constantes.PrefijoRolPersonal, StringComparison.Ordinal))
        {
            return EstadoLogin.CuentaNoPermitida;
        }

        var identidad = new ClaimsIdentity(
            [new Claim(Constantes.ClaimUsuario, usuario), new Claim(Constantes.ClaimRol, rol)],
            CookieAuthenticationDefaults.AuthenticationScheme,
            Constantes.ClaimUsuario,
            Constantes.ClaimRol);
        var propiedades = new AuthenticationProperties
        {
            ExpiresUtc = reloj.GetUtcNow().AddSeconds(token.ExpiresIn),
        };
        propiedades.StoreTokens([new AuthenticationToken { Name = Constantes.NombreTokenApi, Value = token.AccessToken }]);

        await contexto.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad), propiedades);
        return EstadoLogin.Exitoso;
    }

    public Task CerrarAsync(HttpContext contexto) =>
        contexto.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    /// <summary>
    /// Lee sub y rol del token. No valida la firma: la Web lo acaba de recibir de la API por
    /// HTTP y solo lo usa para mostrar la sesión; quien lo valida es la API en cada llamada.
    /// </summary>
    private static (string Usuario, string Rol) LeerClaims(string accessToken)
    {
        var cargaUtil = accessToken.Split('.')[1];
        using var json = JsonDocument.Parse(Base64Url.DecodeFromChars(cargaUtil));
        return (json.RootElement.GetProperty(Constantes.ClaimUsuario).GetString()!,
            json.RootElement.GetProperty(Constantes.ClaimRol).GetString()!);
    }
}
