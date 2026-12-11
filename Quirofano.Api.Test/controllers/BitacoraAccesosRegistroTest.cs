using System.Net;
using System.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>
/// REC-003: cada petición queda en la bitácora de accesos con su código de respuesta, también las
/// rechazadas: sin token o con token inválido (401), sin permiso (403), los logins fallidos y el
/// 429. usuario y rol quedan en null cuando la petición no trae un token válido. Cada caso manda
/// sus peticiones desde su propia IP y revisa en la base exactamente las filas de esa IP.
/// </summary>
public class BitacoraAccesosRegistroTest(QuirofanoApiAccesosFactory factory) : IClassFixture<QuirofanoApiAccesosFactory>
{
    private const string Hora = "2026-12-10T02:00:00";
    private const string LoginFallido = "null|null|POST|/api/auth/token|401";

    [Theory]
    [InlineData("10.28.0.1", nameof(SinTokenAsync), "null|null|GET|/api/interna/sin-endpoint|401")]
    [InlineData("10.28.0.2", nameof(TokenInvalidoAsync), "null|null|GET|/api/interna/sin-endpoint|401")]
    [InlineData("10.28.0.3", nameof(SinPermisoAsync), "prueba-servicio-ce|SERVICIO|GET|/api/externa/v1/bitacora-accesos|403")]
    [InlineData("10.28.0.4", nameof(LoginFallidoAsync), LoginFallido)]
    [InlineData("10.28.0.5", nameof(DemasiadasPeticionesAsync), LoginFallido, LoginFallido, "null|null|POST|/api/auth/token|429")]
    [InlineData("10.28.0.6", nameof(AceptadaAsync), "prueba-token-cirujano|QX_CIRUJANO|GET|/api/interna/salas|200")]
    public async Task Peticion_QuedaEnLaBitacora(string ip, string escenario, params string[] esperadas)
    {
        var escenarios = new Dictionary<string, Func<string, Task>>
        {
            [nameof(SinTokenAsync)] = SinTokenAsync,
            [nameof(TokenInvalidoAsync)] = TokenInvalidoAsync,
            [nameof(SinPermisoAsync)] = SinPermisoAsync,
            [nameof(LoginFallidoAsync)] = LoginFallidoAsync,
            [nameof(DemasiadasPeticionesAsync)] = DemasiadasPeticionesAsync,
            [nameof(AceptadaAsync)] = AceptadaAsync,
        };

        await escenarios[escenario](ip);

        Assert.Equal(esperadas.Select(e => $"{Hora}|{e}").ToList(), await AccesosRegistrados.ConsultarAsync(factory, ip));
    }

    private async Task SinTokenAsync(string ip)
    {
        using var cliente = Cliente(ip);
        using var respuesta = await cliente.GetAsync(Rutas.InternaSinEndpoint);
        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private async Task TokenInvalidoAsync(string ip)
    {
        using var cliente = Cliente(ip);
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TiposRespuesta.Bearer, TokensPrueba.Crear(TokenPrueba.FirmadoConOtraLlave));
        using var respuesta = await cliente.GetAsync(Rutas.InternaSinEndpoint);
        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>El token se pide desde otra IP: aquí solo cuenta la petición rechazada.</summary>
    private async Task SinPermisoAsync(string ip)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioCe);
        cliente.DefaultRequestHeaders.Add(QuirofanoApiAccesosFactory.EncabezadoIp, ip);
        using var respuesta = await cliente.GetAsync(Rutas.BitacoraAccesos);
        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    private async Task LoginFallidoAsync(string ip)
    {
        using var cliente = Cliente(ip);
        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, CuentasPrueba.Cirujano, "secreto-incorrecto");
        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.CredencialesInvalidas);
    }

    /// <summary>Supera el límite de POST api/auth/token de su cuenta desde su IP: los intentos fallidos y el 429.</summary>
    private async Task DemasiadasPeticionesAsync(string ip)
    {
        using var cliente = Cliente(ip);
        for (var intento = 0; intento < QuirofanoApiLimiteFactory.Limite; intento++)
        {
            using var fallido = await ApiCliente.PedirTokenAsync(cliente, CuentasPrueba.NoExiste, "secreto");
            Assert.Equal(HttpStatusCode.Unauthorized, fallido.StatusCode);
        }

        using var respuesta = await ApiCliente.PedirTokenAsync(cliente, CuentasPrueba.NoExiste, "secreto");
        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.TooManyRequests, CodigosError.DemasiadasPeticiones);
    }

    private async Task AceptadaAsync(string ip)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);
        cliente.DefaultRequestHeaders.Add(QuirofanoApiAccesosFactory.EncabezadoIp, ip);
        using var respuesta = await cliente.GetAsync(Rutas.Salas);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    private HttpClient Cliente(string ip)
    {
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Add(QuirofanoApiAccesosFactory.EncabezadoIp, ip);
        return cliente;
    }
}
