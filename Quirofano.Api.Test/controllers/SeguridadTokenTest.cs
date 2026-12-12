using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Npgsql;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>La API acepta los tokens de Seguridad Informática (v1.3) y solo los bien formados.</summary>
public class SeguridadTokenTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>Firma, emisor, audiencia, algoritmo y vigencia, con 30 segundos de tolerancia.</summary>
    [Theory]
    [InlineData("valido", HttpStatusCode.OK)]
    [InlineData("recien-vencido", HttpStatusCode.OK)]
    [InlineData("vencido", HttpStatusCode.Unauthorized)]
    [InlineData("todavia-no-vigente", HttpStatusCode.Unauthorized)]
    [InlineData("firma-alterada", HttpStatusCode.Unauthorized)]
    [InlineData("otro-emisor", HttpStatusCode.Unauthorized)]
    [InlineData("otra-audiencia", HttpStatusCode.Unauthorized)]
    [InlineData("hs256", HttpStatusCode.Unauthorized)]
    [InlineData("sin-token", HttpStatusCode.Unauthorized)]
    public async Task Token_SegunElContrato(string caso, HttpStatusCode esperado)
    {
        var token = new TokenSeguridad { PersonalUuid = "0193a5b0-0000-7000-8000-000000007401" };
        var texto = caso switch
        {
            "recien-vencido" => (token with { EmitidoHaceSegundos = 3620 }).Firmar(),
            "vencido" => (token with { EmitidoHaceSegundos = 3700 }).Firmar(),
            "todavia-no-vigente" => (token with { EmitidoHaceSegundos = -120 }).Firmar(),
            "firma-alterada" => Alterar(token.Firmar()),
            "otro-emisor" => (token with { Emisor = "hospital-otro" }).Firmar(),
            "otra-audiencia" => (token with { Audiencia = "otra-api" }).Firmar(),
            "hs256" => (token with { ConHs256 = true }).Firmar(),
            "sin-token" => null,
            _ => token.Firmar(),
        };
        using var cliente = Cliente(texto);

        using var respuesta = await cliente.GetAsync(Rutas.Salas);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    /// <summary>También las rutas sin endpoint piden token: la política de respaldo.</summary>
    [Theory]
    [InlineData(Rutas.InternaSinEndpoint)]
    [InlineData(Rutas.ExternaSinEndpoint)]
    public async Task RutaSinEndpoint_SinToken_401(string ruta)
    {
        using var cliente = Cliente(null);

        using var respuesta = await cliente.GetAsync(ruta);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>
    /// Con roles de varios módulos cuentan los de Quirófano. Un rol ajeno, aunque sea largo, se
    /// rechaza con 403 y queda en la bitácora; y los errores salen en el formato que corresponde.
    /// </summary>
    [Theory]
    [InlineData("EXP_MEDICO,QX_JEFE", "EXP,QX", HttpStatusCode.OK, false, "QX_JEFE")]
    [InlineData("IMG_PERSONAL_IMAGENOLOGIA", "IMG", HttpStatusCode.Forbidden, false, "IMG_PERSONAL_IMAGENOLOGIA")]
    [InlineData("EXP_MEDICO,TS_ADMIN", "EXP,TS", HttpStatusCode.Forbidden, true, "EXP_MEDICO")]
    public async Task VariosModulos_CuentanLosQueCorresponden(
        string roles, string modulos, HttpStatusCode esperado, bool formatoAnterior, string rolRegistrado)
    {
        var sujeto = $"seg-{rolRegistrado}".ToLowerInvariant();
        var token = new TokenSeguridad
        {
            Sujeto = sujeto, Rol = roles, Modulo = modulos, PersonalUuid = "0193a5b0-0000-7000-8000-000000007402",
        };
        using var cliente = Cliente(token.Firmar());

        using var respuesta = await cliente.GetAsync(Rutas.Salas);

        Assert.Equal(esperado, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var textos = json.RootElement.TryGetProperty("errors", out var errores)
            && errores[0].ValueKind == JsonValueKind.String;
        Assert.Equal(formatoAnterior, textos);
        Assert.Equal(rolRegistrado, await RolRegistradoAsync(sujeto));
    }

    /// <summary>Una persona sin personalUuid no entra: no habría a quién poner como responsable.</summary>
    [Theory]
    [InlineData(null, HttpStatusCode.Forbidden)]
    [InlineData("no-es-un-uuid", HttpStatusCode.Forbidden)]
    [InlineData("0193a5b0-0000-7000-8000-000000007403", HttpStatusCode.OK)]
    public async Task Persona_SinPersonalUuid_403(string? personalUuid, HttpStatusCode esperado)
    {
        using var cliente = Cliente(new TokenSeguridad { PersonalUuid = personalUuid }.Firmar());

        using var respuesta = await cliente.GetAsync(Rutas.Salas);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    private HttpClient Cliente(string? token)
    {
        var cliente = factory.CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
        }

        return cliente;
    }

    private static string Alterar(string token)
    {
        var mitad = token.LastIndexOf('.') + 10;
        return token[..mitad] + (token[mitad] == 'A' ? 'B' : 'A') + token[(mitad + 1)..];
    }

    private async Task<string?> RolRegistradoAsync(string usuario)
    {
        await using var conexion = new NpgsqlConnection(factory.Conexion);
        await conexion.OpenAsync();
        await using var consulta = new NpgsqlCommand(
            "SELECT rol FROM bitacora_accesos WHERE usuario = @usuario ORDER BY id DESC LIMIT 1", conexion);
        consulta.Parameters.AddWithValue("usuario", usuario);
        return (string?)await consulta.ExecuteScalarAsync();
    }
}
