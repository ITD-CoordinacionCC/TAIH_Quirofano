using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>REC-003: Seguridad Informática consulta la bitácora de accesos a la API.</summary>
public class BitacoraAccesosControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string RutaPrevia = Rutas.ExternaSinEndpoint + "/accesos";

    private static readonly List<string> Campos = ["fecha", "usuario", "rol", "metodo", "ruta", "codigoRespuesta", "ip"];

    /// <summary>
    /// Seguridad recibe las peticiones del periodo, con los dos extremos incluidos y solo los campos
    /// del contrato; su propia petición previa aparece con su usuario y su rol. Fuera del periodo, [].
    /// </summary>
    [Theory]
    [InlineData("2026-12-10T00:00:00", "2026-12-10T23:59:59", true)]
    [InlineData("2026-12-10T02:00:00", "2026-12-10T02:00:00", true)]
    [InlineData("2026-12-09T00:00:00", "2026-12-10T01:59:59", false)]
    public async Task ConsultarAccesos_DelPeriodo(string desde, string hasta, bool incluyeLaPrevia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioSeg);
        using var previa = await cliente.GetAsync(RutaPrevia);
        Assert.Equal(HttpStatusCode.NotFound, previa.StatusCode);

        using var respuesta = await cliente.GetAsync(Ruta(desde, hasta));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var accesos = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Accesos)).EnumerateArray().ToList();
        Assert.All(accesos, a => Assert.Equal(Campos, a.EnumerateObject().Select(p => p.Name).ToList()));
        Assert.Equal(incluyeLaPrevia, accesos.Count > 0);
        Assert.Equal(incluyeLaPrevia, accesos.Exists(a =>
            a.GetProperty("fecha").GetString() == "2026-12-10T02:00:00"
            && a.GetProperty("usuario").GetString() == CuentasPrueba.ServicioSeg
            && a.GetProperty("rol").GetString() == Roles.Servicio
            && a.GetProperty("metodo").GetString() == "GET"
            && a.GetProperty("ruta").GetString() == RutaPrevia
            && a.GetProperty("codigoRespuesta").GetInt32() == 404));
    }

    /// <summary>
    /// Quien tiene varios roles queda con todos los de Quirófano separados por coma, sin los de otros
    /// módulos y sin cortar un nombre si no caben.
    /// </summary>
    [Theory]
    [InlineData("varios", "QX_APOYO,QX_LIMPIEZA", "QX_APOYO,QX_LIMPIEZA")]
    [InlineData("ajenos", "EXP_MEDICO,QX_APOYO", "QX_APOYO")]
    [InlineData("largos", "QX_JEFE,QX_CIRUJANO,QX_ANESTESIOLOGO,QX_ENFERMERIA", "QX_JEFE,QX_CIRUJANO,QX_ANESTESIOLOGO")]
    [InlineData("ninguno", "EXP_MEDICO", null)]
    public async Task ConsultarAccesos_ConVariosRoles(string usuario, string roles, string? guardado)
    {
        using var persona = factory.CreateClient();
        persona.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            TiposRespuesta.Bearer, new TokenSeguridad { Sujeto = usuario, Rol = roles }.Firmar());
        using var previa = await persona.GetAsync(RutaPrevia);
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioSeg);

        using var respuesta = await cliente.GetAsync(Ruta("2026-12-10T00:00:00", "2026-12-10T23:59:59"));

        var accesos = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Accesos)).EnumerateArray();
        var acceso = Assert.Single(accesos, a => a.GetProperty("usuario").GetString() == usuario);
        Assert.Equal(guardado, acceso.GetProperty("rol").GetString());
    }

    /// <summary>400 si falta una fecha, no va como yyyy-MM-ddTHH:mm:ss o desde es posterior a hasta. Seguridad recibe el formato anterior.</summary>
    [Theory]
    [InlineData(null, "2026-12-10T23:59:59")]
    [InlineData("2026-12-10T00:00:00", null)]
    [InlineData("2026-12-10", "2026-12-10T23:59:59")]
    [InlineData("2026-12-10T00:00:00", "2026-12-10 23:59:59")]
    [InlineData("2026-12-10T23:59:59", "2026-12-10T00:00:00")]
    public async Task ConsultarAccesos_FechasInvalidas_400(string? desde, string? hasta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioSeg);

        using var respuesta = await cliente.GetAsync(Ruta(desde, hasta));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.RangoFechasInvalido, Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray()).GetString());
    }

    /// <summary>Solo la cuenta de servicio de Seguridad: ni el personal ni otros módulos.</summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioCe)]
    [InlineData(CuentasPrueba.SalasJefe)]
    public async Task ConsultarAccesos_SinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(Ruta("2026-12-10T00:00:00", "2026-12-10T23:59:59"));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData("2026-12-10T00:00:00", "2026-12-10T23:59:59")]
    public async Task ConsultarAccesos_SinToken_401(string desde, string hasta)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.GetAsync(Ruta(desde, hasta));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static string Ruta(string? desde, string? hasta)
    {
        var parametros = new List<(string Nombre, string? Valor)> { ("desde", desde), ("hasta", hasta) }
            .Where(p => p.Valor is not null)
            .Select(p => $"{p.Nombre}={Uri.EscapeDataString(p.Valor!)}");
        return $"{Rutas.BitacoraAccesos}?{string.Join('&', parametros)}";
    }
}
