using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

public class LoginFallaApiTest(QuirofanoWebFallaFactory factory) : IClassFixture<QuirofanoWebFallaFactory>
{
    private const string MensajeNoDisponible = "No se pudo iniciar sesión en este momento. Intenta más tarde.";

    [Theory]
    [InlineData(FallaApi.SinConexion)]
    [InlineData(FallaApi.TiempoAgotado)]
    [InlineData(FallaApi.Indisponible)]
    [InlineData(FallaApi.DemasiadasPeticiones)]
    public async Task IniciarSesion_ApiFalla_AvisaSinAbrirSesion(FallaApi falla)
    {
        factory.Handler.Falla = falla;
        using var cliente = factory.CrearCliente();

        using var respuesta = await WebCliente.IniciarSesionAsync(
            cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(MensajeNoDisponible, WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync()));
        Assert.Null(WebCliente.CookieDeSesion(respuesta));
    }
}
