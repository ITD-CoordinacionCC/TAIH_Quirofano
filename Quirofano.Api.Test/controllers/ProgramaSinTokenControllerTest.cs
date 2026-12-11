using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Controllers;
using Quirofano.Api.Controllers.Externa;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>
/// Acuerdo provisional de la integración (REC-002, REC-004 y REC-006): con QX_PROGRAMA_SIN_TOKEN en
/// true, el programa del día externo también se consulta sin token. Nada más cambia.
/// </summary>
public class ProgramaSinTokenControllerTest(QuirofanoApiProgramaSinTokenFactory factory)
    : IClassFixture<QuirofanoApiProgramaSinTokenFactory>
{
    private const string DelDia = Rutas.ProgramaExterno + "?fecha=" + ProgramaDiaPrueba.Fecha;

    /// <summary>Apagada, que es como viene, o con cualquier valor que no sea true, sigue pidiendo token.</summary>
    [Theory]
    [InlineData("false")]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("si")]
    public async Task Apagada_SinToken_401(string valor)
    {
        using var apagada = factory.WithWebHostBuilder(b => b.UseSetting(OpcionesProgramaSinToken.Variable, valor));
        using var cliente = apagada.CreateClient();

        using var respuesta = await cliente.GetAsync(DelDia);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("TRUE")]
    public async Task Prendida_SinToken_200(string valor)
    {
        using var prendida = factory.WithWebHostBuilder(b => b.UseSetting(OpcionesProgramaSinToken.Variable, valor));
        using var cliente = prendida.CreateClient();

        using var respuesta = await cliente.GetAsync(DelDia);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cirugias = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugias)).EnumerateArray().ToList();
        Assert.Equal(
            [ProgramaDiaPrueba.Primera, ProgramaDiaPrueba.Suspendida, ProgramaDiaPrueba.Cancelada, ProgramaDiaPrueba.Ultima],
            cirugias.Select(c => c.GetProperty("folioCirugia").GetString()));
    }

    /// <summary>Con token todo sigue igual: pasan los módulos del contrato y los demás reciben 403.</summary>
    [Theory]
    [InlineData(CuentasPrueba.Farmacia, HttpStatusCode.OK)]
    [InlineData(CuentasPrueba.ServicioAlm, HttpStatusCode.OK)]
    [InlineData(CuentasPrueba.ServicioTs, HttpStatusCode.OK)]
    [InlineData(CuentasPrueba.ServicioCe, HttpStatusCode.Forbidden)]
    [InlineData(CuentasPrueba.Circulante, HttpStatusCode.Forbidden)]
    public async Task Prendida_ConToken_IgualQueAntes(string cuenta, HttpStatusCode esperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(DelDia);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    /// <summary>Un encabezado Authorization que no sirve no cuenta como "sin token": 401.</summary>
    [Theory]
    [InlineData("Bearer no-es-un-token")]
    [InlineData("Bearer")]
    [InlineData("Basic dXN1YXJpbzpjbGF2ZQ==")]
    public async Task Prendida_ConTokenInvalido_401(string encabezado)
    {
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", encabezado);

        using var respuesta = await cliente.GetAsync(DelDia);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    [Theory]
    [InlineData(TokenPrueba.FirmadoConOtraLlave)]
    public async Task Prendida_ConTokenDeOtraFirma_401(TokenPrueba token)
    {
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TiposRespuesta.Bearer, TokensPrueba.Crear(token));

        using var respuesta = await cliente.GetAsync(DelDia);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>Sin token, el 400 va en el formato anterior.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("?fecha=2026-13-01")]
    public async Task Prendida_SinToken_FechaInvalida_FormatoAnterior(string consulta)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.GetAsync(Rutas.ProgramaExterno + consulta);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(Mensajes.FechaInvalida, await UnicoErrorAnteriorAsync(respuesta));
    }

    /// <summary>Sin token cada IP tiene su límite, y el 429 también va en el formato anterior.</summary>
    [Theory]
    [InlineData("1")]
    public async Task Prendida_SinToken_SuperaElLimite_429FormatoAnterior(string limite)
    {
        using var limitada = factory.WithWebHostBuilder(b => b.UseSetting("LimitePeticiones:General:Limite", limite));
        using var cliente = limitada.CreateClient();
        using var primera = await cliente.GetAsync(DelDia);
        Assert.Equal(HttpStatusCode.OK, primera.StatusCode);

        using var respuesta = await cliente.GetAsync(DelDia);

        Assert.Equal(HttpStatusCode.TooManyRequests, respuesta.StatusCode);
        Assert.Equal(Mensajes.DemasiadasPeticiones, await UnicoErrorAnteriorAsync(respuesta));
    }

    /// <summary>La petición sin token queda en la bitácora de accesos sin usuario ni rol.</summary>
    [Theory]
    [InlineData("10.70.0.1", DelDia, "2026-12-10T02:00:00|null|null|GET|/api/externa/v1/cirugias|200")]
    [InlineData("10.70.0.2", Rutas.ProgramaExterno, "2026-12-10T02:00:00|null|null|GET|/api/externa/v1/cirugias|400")]
    public async Task Prendida_SinToken_QuedaEnLaBitacora(string ip, string ruta, string esperada)
    {
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Add(QuirofanoApiAccesosFactory.EncabezadoIp, ip);

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal([esperada], await AccesosRegistrados.ConsultarAsync(factory, ip));
    }

    /// <summary>
    /// Se recorren todos los endpoints de la API, salvo el de autenticación y el programa externo:
    /// ninguno responde sin token, con la variable prendida.
    /// </summary>
    [Theory]
    [InlineData(40)]
    public async Task Prendida_LosDemasEndpoints_SiguenPidiendoToken(int minimoEsperado)
    {
        using var cliente = factory.CreateClient();
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is { } accion
                && accion.ControllerTypeInfo.AsType() != typeof(AuthController)
                && accion.ControllerTypeInfo.AsType() != typeof(CirugiasV1Controller))
            .ToList();
        Assert.True(endpoints.Count >= minimoEsperado, $"Solo se encontraron {endpoints.Count} endpoints.");

        foreach (var endpoint in endpoints)
        {
            var ruta = "/" + string.Join('/', endpoint.RoutePattern.RawText!.Split('/')
                .Select(parte => parte.StartsWith('{') ? "0193a5b0-0000-7000-8000-000000000001" : parte));
            var metodo = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

            using var respuesta = await cliente.SendAsync(peticion);

            Assert.True(respuesta.StatusCode == HttpStatusCode.Unauthorized, $"{metodo} {ruta}: {(int)respuesta.StatusCode}");
        }
    }

    private static async Task<string?> UnicoErrorAnteriorAsync(HttpResponseMessage respuesta)
    {
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray()).GetString();
    }
}
