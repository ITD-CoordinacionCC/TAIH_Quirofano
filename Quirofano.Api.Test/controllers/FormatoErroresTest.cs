using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>
/// Los módulos de FormatoErroresAnterior (TS, SEG, ALM y FAR) reciben { "errors": [ "texto" ] };
/// los demás, el formato de CONTRATO-HOSPITAL v0.2. Aplica a la respuesta del controller y al 429.
/// </summary>
public class FormatoErroresTest(QuirofanoApiLimiteGeneralFactory factory) : IClassFixture<QuirofanoApiLimiteGeneralFactory>
{
    [Theory]
    [InlineData(CuentasPrueba.Farmacia, CuentasPrueba.SecretoFarmacia)]
    public async Task Errores_ModuloConFormatoAnterior_RespondeListaDeTextos(string clientId, string secreto)
    {
        var (enController, en429) = await ProvocarErroresAsync(clientId, secreto);
        using (enController)
        using (en429)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, enController.StatusCode);
            Assert.Equal(Mensajes.CredencialesInvalidas, await PrimerErrorAsync(enController));
            Assert.Equal(HttpStatusCode.TooManyRequests, en429.StatusCode);
            Assert.Equal(Mensajes.DemasiadasPeticiones, await PrimerErrorAsync(en429));
        }
    }

    [Theory]
    [InlineData(CuentasPrueba.PisoHos, CuentasPrueba.SecretoPisoHos)]
    public async Task Errores_OtroModulo_RespondeFormatoNuevo(string clientId, string secreto)
    {
        var (enController, en429) = await ProvocarErroresAsync(clientId, secreto);
        using (enController)
        using (en429)
        {
            await ErroresEsperados.AfirmarAsync(enController, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas);
            await ErroresEsperados.AfirmarAsync(en429, HttpStatusCode.TooManyRequests, CodigosError.DemasiadasPeticiones);
        }
    }

    /// <summary>
    /// Con el token del módulo: un error del controller (credenciales inválidas) y, al agotar el
    /// límite general de ese usuario, un 429.
    /// </summary>
    private async Task<(HttpResponseMessage EnController, HttpResponseMessage En429)> ProvocarErroresAsync(
        string clientId, string secreto)
    {
        using var cliente = factory.CreateClient();
        using (var respuesta = await ApiCliente.PedirTokenAsync(cliente, clientId, secreto))
        {
            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var token = json.RootElement.GetProperty("data").GetProperty("attributes").GetProperty("accessToken").GetString();
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
        }

        var enController = await ApiCliente.PedirTokenAsync(cliente, clientId, "secreto-incorrecto");
        for (var intento = 1; intento < QuirofanoApiLimiteGeneralFactory.Limite; intento++)
        {
            using var permitida = await cliente.GetAsync(Rutas.ExternaSinEndpoint);
            Assert.Equal(HttpStatusCode.NotFound, permitida.StatusCode);
        }

        return (enController, await cliente.GetAsync(Rutas.ExternaSinEndpoint));
    }

    private static async Task<string?> PrimerErrorAsync(HttpResponseMessage respuesta)
    {
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray()).GetString();
    }
}
