using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class LimiteGeneralTest(QuirofanoApiLimiteGeneralFactory factory) : IClassFixture<QuirofanoApiLimiteGeneralFactory>
{
    /// <summary>
    /// Con token, el límite general es por usuario (claim sub): el usuario que lo supera recibe
    /// 429 y otro usuario desde la misma IP sigue. Sin token, el límite es por IP y no lo
    /// consumen los usuarios autenticados.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano, CuentasPrueba.SecretoCirujano, CuentasPrueba.Farmacia, CuentasPrueba.SecretoFarmacia)]
    public async Task General_UnUsuarioSuperaElLimite_ElOtroYLaIpSiguen(
        string usuarioAgotado, string secretoAgotado, string usuarioOtro, string secretoOtro)
    {
        using var agotado = await ClienteConTokenAsync(usuarioAgotado, secretoAgotado);
        using var otro = await ClienteConTokenAsync(usuarioOtro, secretoOtro);
        using var anonimo = factory.CreateClient();
        for (var intento = 0; intento < QuirofanoApiLimiteGeneralFactory.Limite; intento++)
        {
            using var permitida = await agotado.GetAsync(Rutas.InternaSinEndpoint);
            Assert.Equal(HttpStatusCode.NotFound, permitida.StatusCode);
        }

        using var rechazada = await agotado.GetAsync(Rutas.InternaSinEndpoint);
        using var delOtro = await otro.GetAsync(Rutas.InternaSinEndpoint);
        using var sinToken = await anonimo.GetAsync(Rutas.InternaSinEndpoint);
        using var sinTokenExcedido = await anonimo.GetAsync(Rutas.InternaSinEndpoint);

        Assert.Equal(HttpStatusCode.TooManyRequests, rechazada.StatusCode);
        using var json = JsonDocument.Parse(await rechazada.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.DemasiadasPeticiones, json.RootElement.GetProperty("errors")[0].GetString());
        Assert.Equal(HttpStatusCode.NotFound, delOtro.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, sinToken.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, sinTokenExcedido.StatusCode);
    }

    /// <summary>Pide el token (dos peticiones anónimas que cuentan para la IP) y lo deja en el cliente.</summary>
    private async Task<HttpClient> ClienteConTokenAsync(string clientId, string secreto)
    {
        var cliente = factory.CreateClient();
        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, clientId, secreto);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("attributes").GetProperty("accessToken").GetString();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
        return cliente;
    }
}
