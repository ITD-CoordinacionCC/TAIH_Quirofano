using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>Los campos explican con un ejemplo qué escribir, y la lista de errores solo aparece si hay errores.</summary>
public class AyudaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    [Theory]
    [InlineData(Rutas.Equipo + "?folio=" + RecorridoWebPrueba.DeHoy, "El UUID que Trabajo Social le dio a la persona, como ")]
    [InlineData(Rutas.Verificacion + "?folio=" + RecorridoWebPrueba.DeHoy, "Anestesiólogo, circulante o instrumentista del equipo de esta cirugía.")]
    [InlineData(Rutas.Reposicion, "Ejemplo: GAS-EST-10X10, 5.")]
    [InlineData(Rutas.Bitacora, "El número de la etiqueta del equipo, como INV-ALM-000001.")]
    [InlineData(Rutas.Acceso, "Como SALA-02.")]
    [InlineData(Rutas.Salas, "Como SALA-06.")]
    public async Task Pagina_ExplicaSusCampos_SinListaDeErroresVacia(string ruta, string ayuda)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains(ayuda, html);
        Assert.DoesNotContain("data-valmsg-summary", html);
    }

    /// <summary>Con un dato que no se puede leer, la lista de errores sí aparece.</summary>
    [Theory]
    [InlineData(Rutas.Reposicion, "cinco", "The value 'cinco' is not valid for Cantidad.")]
    public async Task Formulario_Incompleto_MuestraLaListaDeErrores(string ruta, string cantidad, string error)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe);

        using var respuesta = await WebCliente.EnviarFormularioAsync(
            cliente, ruta, ruta, new Dictionary<string, string> { ["Requisicion.Articulos[0].Cantidad"] = cantidad });

        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains("data-valmsg-summary", html);
        Assert.Contains($"<li>{error}</li>", html);
    }
}
