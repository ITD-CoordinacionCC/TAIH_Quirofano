using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-21.2 desde la página de solicitudes, cuando no hay ninguna sala libre.</summary>
public class EmergenciaPageTest(QuirofanoWebSinSalasFactory factory) : IClassFixture<QuirofanoWebSinSalasFactory>
{
    /// <summary>Sin sala libre, la emergencia entra en la elegida y el mensaje dice qué cirugía se recorrió y a qué hora.</summary>
    [Theory]
    [InlineData(PrioridadWebPrueba.Emergencia, PrioridadWebPrueba.Sala, "2027-03-10T09:00",
        "Se recorrieron por la emergencia: " + PrioridadWebPrueba.Electiva + " a 2027-03-10 10:00.")]
    public async Task Programar_EmergenciaSinSalaLibre_MuestraLosRetrasos(string folio, string claveSala, string inicio, string mensajeEsperado)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var respuesta = await WebCliente.EnviarFormularioAsync(cliente, Rutas.Solicitudes, Rutas.Programar, new Dictionary<string, string>
        {
            ["Programacion.FolioSolicitud"] = folio,
            ["Programacion.ClaveSala"] = claveSala,
            ["Programacion.InicioProgramado"] = inicio,
        });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains(mensajeEsperado, html);
        Assert.DoesNotContain("estaba ocupada y la emergencia", html);
    }
}
