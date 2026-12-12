using System.Net;
using Microsoft.AspNetCore.WebUtilities;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>El inicio y el cierre de sesión por el SSO de Seguridad Informática.</summary>
public class SsoPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>Sin sesión, una página protegida manda a Seguridad con Authorization Code y PKCE.</summary>
    [Theory]
    [InlineData(Rutas.Inicio)]
    [InlineData(Rutas.Salas)]
    public async Task PaginaProtegida_SinSesion_RedirigeAAutorizarConPkce(string ruta)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var destino = respuesta.Headers.Location!;
        Assert.Equal(SeguridadWebFalsa.Url + "/connect/authorize", destino.GetLeftPart(UriPartial.Path));
        var parametros = QueryHelpers.ParseQuery(destino.Query);
        Assert.Equal("S256", parametros["code_challenge_method"]);
        Assert.Equal("code", parametros["response_type"]);
        // Con code, query es el modo por omisión y no se envía.
        Assert.False(parametros.ContainsKey("response_mode"));
        Assert.Equal("openid", parametros["scope"]);
        Assert.Equal("qx-web", parametros["client_id"]);
        Assert.Equal("https://localhost/signin-oidc", parametros["redirect_uri"]);
    }

    /// <summary>
    /// Al volver de Seguridad se abre la sesión con los roles del access_token; sin un rol de
    /// quirófano no se abre.
    /// </summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, "/", true)]
    [InlineData(CuentasWebPrueba.Servicio, "/Sesion", false)]
    public async Task RegresoDeSeguridad_SegunElRol_AbreLaSesion(string usuario, string destino, bool abreSesion)
    {
        using var cliente = factory.CrearCliente();
        using var reto = await cliente.GetAsync(Rutas.Inicio);
        var pedido = QueryHelpers.ParseQuery(reto.Headers.Location!.Query);
        var codigo = SeguridadWebFalsa.Codigo(usuario, pedido["nonce"].ToString());

        using var regreso = await cliente.GetAsync(
            $"/signin-oidc?code={codigo}&state={Uri.EscapeDataString(pedido["state"].ToString())}");

        Assert.Equal(HttpStatusCode.Redirect, regreso.StatusCode);
        Assert.EndsWith(destino, regreso.Headers.Location!.OriginalString);
        var cookie = WebCliente.CookieDeSesion(regreso)?.ToLowerInvariant();
        Assert.Equal(abreSesion, cookie is not null);
        if (abreSesion)
        {
            Assert.Contains("httponly", cookie);
            Assert.Contains("secure", cookie);
            Assert.Contains("samesite=lax", cookie);
            var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Inicio);
            Assert.Contains(usuario, html);
            Assert.Contains("Jefe de quir", html);
        }
    }

    /// <summary>Si Seguridad regresa un error, se avisa y no se abre sesión.</summary>
    [Theory]
    [InlineData("access_denied")]
    public async Task RegresoDeSeguridad_ConError_Avisa(string error)
    {
        using var cliente = factory.CrearCliente();
        using var reto = await cliente.GetAsync(Rutas.Inicio);
        var estado = QueryHelpers.ParseQuery(reto.Headers.Location!.Query)["state"].ToString();

        using var regreso = await cliente.GetAsync($"/signin-oidc?error={error}&state={Uri.EscapeDataString(estado)}");

        Assert.Equal(Rutas.Sesion, regreso.Headers.Location!.OriginalString);
        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Sesion);
        Assert.Contains("No se pudo entrar al quirófano.", html);
    }

    /// <summary>Salir cierra la sesión de la Web y la de Seguridad, sin tokens en la URL.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe)]
    public async Task CerrarSesion_CierraTambienLaDeSeguridad(string usuario)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, string.Empty);

        using var salir = await WebCliente.CerrarSesionAsync(cliente);

        Assert.Equal(HttpStatusCode.Redirect, salir.StatusCode);
        var destino = salir.Headers.Location!;
        Assert.Equal(SeguridadWebFalsa.Url + "/connect/logout", destino.GetLeftPart(UriPartial.Path));
        var parametros = QueryHelpers.ParseQuery(destino.Query);
        Assert.Equal("qx-web", parametros["client_id"]);
        Assert.Equal("https://localhost/signout-callback-oidc", parametros["post_logout_redirect_uri"]);
        Assert.False(parametros.ContainsKey("id_token_hint"));
        using var inicio = await cliente.GetAsync(Rutas.Inicio);
        Assert.Equal(HttpStatusCode.Redirect, inicio.StatusCode);
    }
}
