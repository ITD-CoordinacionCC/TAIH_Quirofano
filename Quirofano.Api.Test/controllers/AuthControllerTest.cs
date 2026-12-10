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
    [InlineData(CuentasPrueba.PisoHos, CuentasPrueba.SecretoPisoHos, Roles.Servicio, "HOS")]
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
    [InlineData(CuentasPrueba.Cirujano, "secreto-incorrecto", HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas)]
    [InlineData(CuentasPrueba.NoExiste, CuentasPrueba.SecretoCirujano, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas)]
    [InlineData(CuentasPrueba.Inactiva, CuentasPrueba.SecretoInactiva, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas)]
    [InlineData(CuentasPrueba.ClientIdMuyLargo, CuentasPrueba.SecretoCirujano, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas)]
    [InlineData(CuentasPrueba.Cirujano, CuentasPrueba.SecretoMuyLargo, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas)]
    [InlineData(CuentasPrueba.Cirujano, "", HttpStatusCode.BadRequest, CodigosError.CredencialesRequeridas)]
    [InlineData("", CuentasPrueba.SecretoCirujano, HttpStatusCode.BadRequest, CodigosError.CredencialesRequeridas)]
    public async Task Token_CredencialesInvalidas_NoEmiteToken(
        string clientId, string secreto, HttpStatusCode codigoEsperado, string codigoError)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, clientId, secreto);

        await ErroresEsperados.AfirmarAsync(respuesta, codigoEsperado, codigoError);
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

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }
}
