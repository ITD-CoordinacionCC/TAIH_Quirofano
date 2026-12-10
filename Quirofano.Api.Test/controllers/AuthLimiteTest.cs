using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class AuthLimiteTest(QuirofanoApiLimiteFactory factory) : IClassFixture<QuirofanoApiLimiteFactory>
{
    [Theory]
    [InlineData(QuirofanoApiLimiteFactory.Limite, CuentasPrueba.NoExiste)]
    public async Task Token_SuperaElLimite_Responde429(int limite, string clientId)
    {
        using var cliente = factory.CreateClient();
        for (var intento = 0; intento < limite; intento++)
        {
            using var permitida = await ApiCliente.PedirTokenAsync(cliente, clientId, "secreto");
            Assert.Equal(HttpStatusCode.Unauthorized, permitida.StatusCode);
        }

        using var rechazada = await ApiCliente.PedirTokenAsync(cliente, clientId, "secreto");

        Assert.Equal(HttpStatusCode.TooManyRequests, rechazada.StatusCode);
        using var json = JsonDocument.Parse(await rechazada.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.DemasiadasPeticiones, json.RootElement.GetProperty("errors")[0].GetString());
    }
}
