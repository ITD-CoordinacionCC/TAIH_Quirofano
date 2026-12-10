using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class AuthLimiteTest(QuirofanoApiLimiteFactory factory) : IClassFixture<QuirofanoApiLimiteFactory>
{
    /// <summary>
    /// Una cuenta que supera su límite recibe 429; otra cuenta desde la misma IP (como los
    /// usuarios que entran por la Web) sigue recibiendo su respuesta normal.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.NoExiste, CuentasPrueba.Cirujano, CuentasPrueba.SecretoCirujano)]
    public async Task Token_UnaCuentaSuperaElLimite_LaOtraSigue(string clientIdAgotado, string clientIdOtro, string secretoOtro)
    {
        using var cliente = factory.CreateClient();
        for (var intento = 0; intento < QuirofanoApiLimiteFactory.Limite; intento++)
        {
            using var permitida = await ApiCliente.PedirTokenAsync(cliente, clientIdAgotado, "secreto");
            Assert.Equal(HttpStatusCode.Unauthorized, permitida.StatusCode);
        }

        using var rechazada = await ApiCliente.PedirTokenAsync(cliente, clientIdAgotado, "secreto");
        using var otraCuenta = await ApiCliente.PedirTokenAsync(cliente, clientIdOtro, secretoOtro);

        Assert.Equal(HttpStatusCode.TooManyRequests, rechazada.StatusCode);
        using var json = JsonDocument.Parse(await rechazada.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.DemasiadasPeticiones, json.RootElement.GetProperty("errors")[0].GetString());
        Assert.Equal(HttpStatusCode.OK, otraCuenta.StatusCode);
    }
}
