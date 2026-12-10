using System.Net;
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
        using var agotado = await ApiCliente.CrearConTokenAsync(factory, usuarioAgotado, secretoAgotado);
        using var otro = await ApiCliente.CrearConTokenAsync(factory, usuarioOtro, secretoOtro);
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

        await ErroresEsperados.AfirmarAsync(rechazada, HttpStatusCode.TooManyRequests, CodigosError.DemasiadasPeticiones);
        Assert.Equal(HttpStatusCode.NotFound, delOtro.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, sinToken.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, sinTokenExcedido.StatusCode);
    }
}
