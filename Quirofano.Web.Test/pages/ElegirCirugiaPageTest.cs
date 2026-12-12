using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>Las páginas que trabajan sobre una cirugía dejan elegirla del programa de hoy o escribir su folio.</summary>
public class ElegirCirugiaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    [Theory]
    [InlineData(Rutas.Ficha)]
    [InlineData(Rutas.Equipo)]
    [InlineData(Rutas.Verificacion)]
    [InlineData(Rutas.CirugiaSegura)]
    [InlineData(Rutas.Anestesia)]
    [InlineData(Rutas.Sangre)]
    [InlineData(Rutas.Medicamentos)]
    [InlineData(Rutas.Imagen)]
    [InlineData(Rutas.Consumos)]
    [InlineData(Rutas.Incidencias)]
    [InlineData(Rutas.Nota)]
    [InlineData(Rutas.Entrega)]
    [InlineData(Rutas.ProgramacionCirugia)]
    public async Task Pagina_OfreceLasCirugiasDeHoyYEscribirElFolio(string ruta)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var sinElegir = await WebCliente.LeerPaginaAsync(cliente, ruta);
        var elegida = await WebCliente.LeerPaginaAsync(cliente, $"{ruta}?folio={RecorridoWebPrueba.DeHoy}");

        Assert.Contains($"<option value=\"{RecorridoWebPrueba.DeHoy}\">22:00 · {RecorridoWebPrueba.DeHoy} · {RecorridoWebPrueba.Sala} · ", sinElegir);
        Assert.Contains("<input class=\"form-control\" id=\"folio\" name=\"folio\" maxlength=\"20\"", sinElegir);
        Assert.Contains($"<option value=\"{RecorridoWebPrueba.DeHoy}\" selected=\"selected\">", elegida);
        Assert.Contains($"name=\"folio\" maxlength=\"20\" value=\"{RecorridoWebPrueba.DeHoy}\"", elegida);
    }
}
