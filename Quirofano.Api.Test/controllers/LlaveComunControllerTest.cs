using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>Acuerdo provisional con Consulta Externa: la API externa acepta sus tokens de la llave común.</summary>
public class LlaveComunControllerTest(QuirofanoApiLlaveComunFactory factory) : IClassFixture<QuirofanoApiLlaveComunFactory>
{
    private const string Procedimientos = "/api/externa/v1/procedimientos";
    private const string Solicitud = "/api/externa/v1/solicitudes-cirugia";

    /// <summary>Un token válido de Consulta Externa entra a sus endpoints, aunque su sub sea largo.</summary>
    [Theory]
    [InlineData(Procedimientos, "consulta-externa", HttpStatusCode.OK)]
    [InlineData(Solicitud + "/QX-SOL-NO-EXISTE", "consulta-externa", HttpStatusCode.NotFound)]
    [InlineData(Procedimientos, "un-sujeto-de-otro-modulo-mucho-mas-largo-que-la-columna-de-usuario-de-la-bitacora", HttpStatusCode.OK)]
    public async Task TokenDeConsultaExterna_EnLaApiExterna_SeAcepta(string ruta, string sujeto, HttpStatusCode esperado)
    {
        using var cliente = Cliente(factory, new TokenComun { Sujeto = sujeto });

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    /// <summary>
    /// 403 para un módulo que no está en ModulosLlaveComun, un token con varios módulos aunque uno
    /// sea CE, un rol que no es SERVICIO o un endpoint que no es de Consulta Externa. Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData("URG", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("URG", Roles.Servicio, "POST", Solicitud)]
    [InlineData("PH", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("LAB", Roles.Servicio, "GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData("", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("CE", Roles.Jefe, "GET", Procedimientos)]
    [InlineData("CE", Roles.Servicio, "GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData("CE,TS", Roles.Servicio, "GET", "/api/externa/v1/cirugias?fecha=2026-12-10")]
    [InlineData("CE,SEG", Roles.Servicio, "GET", "/api/externa/v1/bitacora-accesos?desde=2026-12-01&hasta=2026-12-10")]
    [InlineData("URG,CE", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("CE,CE", Roles.Servicio, "GET", Procedimientos)]
    public async Task TokenComun_SinPermiso_403(string modulo, string rol, string metodo, string ruta)
    {
        using var cliente = Cliente(factory, new TokenComun { Modulo = modulo, Rol = rol });
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

        using var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Contains(CodigosError.SinPermiso, await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>401 con otra firma, otro emisor, otra audiencia o un token vencido.</summary>
    [Theory]
    [InlineData("otra-llave-que-no-es-la-comun-0123456789abcdef", "hospital-seguridad", "hospital-api", 0)]
    [InlineData(QuirofanoApiFactory.LlavePrueba, "hospital-seguridad", "hospital-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "otro-emisor", "hospital-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-quirofano", "quirofano-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-seguridad", "otra-audiencia", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-seguridad", "hospital-api", 61)]
    public async Task TokenComun_FirmaEmisorOVigenciaIncorrectos_401(string llave, string emisor, string audiencia, int emitidoHaceMinutos)
    {
        using var cliente = Cliente(factory,
            new TokenComun { Llave = llave, Emisor = emisor, Audiencia = audiencia, EmitidoHaceMinutos = emitidoHaceMinutos });

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>401, nunca 500, para algo con forma de token que no se puede leer.</summary>
    [Theory]
    [InlineData("a.b.c")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.no-es-json.firma")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.bm8gZXMganNvbg.firma")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.W10.firma")]
    [InlineData("..")]
    public async Task TokenMalFormado_EnLaApiExterna_401(string token)
    {
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>La API interna nunca acepta la llave común, sea cual sea el rol que diga el token.</summary>
    [Theory]
    [InlineData(Roles.Servicio, "GET", "/api/interna/salas")]
    [InlineData(Roles.Jefe, "GET", "/api/interna/salas")]
    [InlineData(Roles.Jefe, "POST", "/api/interna/salas")]
    [InlineData(Roles.Cirujano, "GET", "/api/interna/programa")]
    public async Task TokenComun_EnLaApiInterna_401(string rol, string metodo, string ruta)
    {
        using var cliente = Cliente(factory, new TokenComun { Rol = rol });
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>Con la llave vacía el esquema está apagado, y una llave demasiado corta no deja arrancar la API.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("corta")]
    public async Task LlaveComun_VaciaOCorta_NoSeAcepta(string llave)
    {
        using var otra = factory.WithWebHostBuilder(builder => builder.UseSetting(OpcionesLlaveComun.VariableLlave, llave));
        if (llave.Length > 0)
        {
            Assert.Throws<OptionsValidationException>(() => otra.CreateClient());
            return;
        }

        using var cliente = Cliente(otra, new TokenComun());

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static HttpClient Cliente(WebApplicationFactory<Program> api, TokenComun token)
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token.Firmar());
        return cliente;
    }
}
