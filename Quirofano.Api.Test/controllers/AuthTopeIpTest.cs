using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class AuthTopeIpTest(QuirofanoApiTopeIpFactory factory) : IClassFixture<QuirofanoApiTopeIpFactory>
{
    /// <summary>
    /// Desde una sola IP no se pueden probar muchas cuentas distintas: al llegar al tope por IP,
    /// una cuenta nueva recibe 429 aunque no haya usado su propio límite. Las demás rutas no
    /// tienen este tope.
    /// </summary>
    [Theory]
    [InlineData("prueba-tope-ip-", Rutas.InternaSinEndpoint)]
    public async Task Token_MuchasCuentasDesdeUnaIp_Responde429(string prefijoCuenta, string otraRuta)
    {
        using var cliente = factory.CreateClient();
        for (var cuenta = 0; cuenta < QuirofanoApiTopeIpFactory.Limite; cuenta++)
        {
            using var permitida = await ApiCliente.PedirTokenAsync(cliente, $"{prefijoCuenta}{cuenta}", "secreto");
            Assert.Equal(HttpStatusCode.Unauthorized, permitida.StatusCode);
        }

        using var rechazada = await ApiCliente.PedirTokenAsync(cliente, $"{prefijoCuenta}nueva", "secreto");
        using var otra = await cliente.GetAsync(otraRuta);

        Assert.Equal(HttpStatusCode.TooManyRequests, rechazada.StatusCode);
        using var json = JsonDocument.Parse(await rechazada.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.DemasiadasPeticiones, json.RootElement.GetProperty("errors")[0].GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, otra.StatusCode);
    }
}
