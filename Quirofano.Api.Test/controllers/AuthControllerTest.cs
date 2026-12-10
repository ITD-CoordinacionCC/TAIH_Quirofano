using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class AuthControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const int VigenciaMinutos = 60;
    private const string Emisor = "hospital-quirofano";

    [Theory]
    [InlineData(CuentasPrueba.Cirujano, CuentasPrueba.SecretoCirujano, Roles.Cirujano, null)]
    [InlineData(CuentasPrueba.Farmacia, CuentasPrueba.SecretoFarmacia, Roles.Servicio, "FAR")]
    public async Task Token_CredencialesValidas_EmiteTokenQueLaApiAcepta(
        string clientId, string secreto, string rol, string? modulo)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, clientId, secreto);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var datos = json.RootElement.GetProperty("data");
        Assert.Equal(TiposRespuesta.Token, datos.GetProperty("type").GetString());
        var atributos = datos.GetProperty("attributes");
        Assert.Equal(TiposRespuesta.Bearer, atributos.GetProperty("tokenType").GetString());
        Assert.Equal(VigenciaMinutos * 60, atributos.GetProperty("expiresIn").GetInt32());

        var accessToken = atributos.GetProperty("accessToken").GetString()!;
        var token = new JsonWebToken(accessToken);
        Assert.Equal(clientId, token.Subject);
        Assert.Equal(Emisor, token.Issuer);
        Assert.Equal(rol, token.GetClaim(Claims.Rol).Value);
        Assert.Equal(modulo, token.TryGetClaim(Claims.Modulo, out var claimModulo) ? claimModulo.Value : null);
        Assert.Equal(Reloj.Inicio.AddMinutes(VigenciaMinutos).UtcDateTime, token.ValidTo);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, accessToken);
        using var conToken = await cliente.GetAsync(Rutas.InternaSinEndpoint);
        Assert.Equal(HttpStatusCode.NotFound, conToken.StatusCode);
    }

    [Theory]
    [InlineData(CuentasPrueba.Cirujano, "secreto-incorrecto", HttpStatusCode.Unauthorized)]
    [InlineData(CuentasPrueba.NoExiste, CuentasPrueba.SecretoCirujano, HttpStatusCode.Unauthorized)]
    [InlineData(CuentasPrueba.Inactiva, CuentasPrueba.SecretoInactiva, HttpStatusCode.Unauthorized)]
    [InlineData(CuentasPrueba.ClientIdMuyLargo, CuentasPrueba.SecretoCirujano, HttpStatusCode.Unauthorized)]
    [InlineData(CuentasPrueba.Cirujano, CuentasPrueba.SecretoMuyLargo, HttpStatusCode.Unauthorized)]
    [InlineData(CuentasPrueba.Cirujano, "", HttpStatusCode.BadRequest)]
    [InlineData("", CuentasPrueba.SecretoCirujano, HttpStatusCode.BadRequest)]
    public async Task Token_CredencialesInvalidas_NoEmiteToken(
        string clientId, string secreto, HttpStatusCode codigoEsperado)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, clientId, secreto);

        Assert.Equal(codigoEsperado, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.TryGetProperty("data", out _));
        Assert.NotEmpty(json.RootElement.GetProperty("errors").EnumerateArray());
    }

    [Theory]
    [InlineData(Rutas.InternaSinEndpoint, TokenPrueba.Ninguno)]
    [InlineData(Rutas.ExternaSinEndpoint, TokenPrueba.Ninguno)]
    [InlineData(Rutas.InternaSinEndpoint, TokenPrueba.Vencido)]
    [InlineData(Rutas.InternaSinEndpoint, TokenPrueba.TodaviaNoVigente)]
    [InlineData(Rutas.InternaSinEndpoint, TokenPrueba.FirmadoConOtraLlave)]
    public async Task SinTokenValido_RutasDeLaApi_Responden401(string ruta, TokenPrueba tokenPrueba)
    {
        using var cliente = factory.CreateClient();
        var token = TokensPrueba.Crear(tokenPrueba);
        cliente.DefaultRequestHeaders.Authorization =
            token is null ? null : new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.SinToken, json.RootElement.GetProperty("errors")[0].GetString());
    }
}
