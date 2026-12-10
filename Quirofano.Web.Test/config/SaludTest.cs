using System.Net;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.config;

public class SaludTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    [Theory]
    [InlineData(Rutas.Salud, HttpStatusCode.OK, "Healthy")]
    public async Task Salud_SinToken_RespondeSano(string ruta, HttpStatusCode codigoEsperado, string cuerpoEsperado)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(codigoEsperado, respuesta.StatusCode);
        Assert.Equal(cuerpoEsperado, await respuesta.Content.ReadAsStringAsync());
    }
}
