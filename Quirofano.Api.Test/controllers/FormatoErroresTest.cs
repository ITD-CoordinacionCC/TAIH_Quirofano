using System.Net;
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
    [InlineData(CuentasPrueba.Farmacia, Rutas.ProgramaExterno + "?fecha=2026-13-01", HttpStatusCode.BadRequest)]
    public async Task Errores_ModuloConFormatoAnterior_RespondeListaDeTextos(string cuenta, string ruta, HttpStatusCode esperado)
    {
        var (enController, en429) = await ProvocarErroresAsync(cuenta, ruta);
        using (enController)
        using (en429)
        {
            Assert.Equal(esperado, enController.StatusCode);
            Assert.NotEmpty((await PrimerErrorAsync(enController))!);
            Assert.Equal(HttpStatusCode.TooManyRequests, en429.StatusCode);
            Assert.Equal(Mensajes.DemasiadasPeticiones, await PrimerErrorAsync(en429));
        }
    }

    [Theory]
    [InlineData(CuentasPrueba.ServicioCe, Rutas.SolicitudesExterna + "/QX-SOL-NO-EXISTE", CodigosError.SolicitudNoEncontrada)]
    public async Task Errores_OtroModulo_RespondeFormatoNuevo(string cuenta, string ruta, string codigoError)
    {
        var (enController, en429) = await ProvocarErroresAsync(cuenta, ruta);
        using (enController)
        using (en429)
        {
            await ErroresEsperados.AfirmarAsync(enController, HttpStatusCode.NotFound, codigoError);
            await ErroresEsperados.AfirmarAsync(en429, HttpStatusCode.TooManyRequests, CodigosError.DemasiadasPeticiones);
        }
    }

    /// <summary>Con el token del módulo: un error del controller y, al agotar el límite general, un 429.</summary>
    private async Task<(HttpResponseMessage EnController, HttpResponseMessage En429)> ProvocarErroresAsync(string cuenta, string ruta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        var enController = await cliente.GetAsync(ruta);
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
