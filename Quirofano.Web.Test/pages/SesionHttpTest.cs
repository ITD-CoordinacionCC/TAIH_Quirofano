using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

public class SesionHttpTest(QuirofanoWebHttpFactory factory) : IClassFixture<QuirofanoWebHttpFactory>
{
    /// <summary>
    /// Con Sesion:CookieSoloHttps=false, la cookie es Secure solo por HTTPS: por HTTP se guarda sin
    /// Secure y la sesión funciona; por HTTPS sigue siendo Secure.
    /// </summary>
    [Theory]
    [InlineData("http://localhost", false)]
    [InlineData("https://localhost", true)]
    public async Task IniciarSesion_CookieSoloHttpsDesactivada_SecureSegunLaPeticion(string direccion, bool esperaSecure)
    {
        using var cliente = factory.CrearCliente(direccion);

        using var respuesta = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var cookie = WebCliente.CookieDeSesion(respuesta)!.ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal(esperaSecure, cookie.Contains("; secure", StringComparison.Ordinal));
        using var inicio = await cliente.GetAsync(Rutas.Inicio);
        Assert.Equal(HttpStatusCode.OK, inicio.StatusCode);
    }
}
