using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

public class SeguridadPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    [Theory]
    [InlineData(Rutas.Login)]
    [InlineData(Rutas.Salir)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Usuario"] = CuentasWebPrueba.Jefe,
            ["Contrasena"] = CuentasWebPrueba.SecretoJefe,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Null(WebCliente.CookieDeSesion(respuesta));
    }

    [Theory]
    [InlineData(Rutas.Inicio, Rutas.LoginConRegreso)]
    public async Task Pagina_SinSesion_RedirigeALogin(string ruta, string loginEsperado)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.EndsWith(loginEsperado, respuesta.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData(Rutas.Login)]
    [InlineData(Rutas.Error)]
    public async Task Pagina_Anonima_EnviaEncabezadosDeSeguridad(string ruta)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var politica = string.Join(';', respuesta.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", politica);
        Assert.Contains("frame-ancestors 'none'", politica);
        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
    }
}
