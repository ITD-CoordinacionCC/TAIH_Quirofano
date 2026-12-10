using System.Net;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.config;

public class SaludTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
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
