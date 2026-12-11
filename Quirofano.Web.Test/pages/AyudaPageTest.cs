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
    [InlineData(Rutas.Verificacion + "?folio=" + RecorridoWebPrueba.DeHoy, "Usuario de la enfermera o del anestesiólogo, como qx-enfermeria-01.")]
    [InlineData(Rutas.Reposicion, "Ejemplo: ALM-GASA-10X10, 200, PIEZA.")]
    [InlineData(Rutas.Bitacora, "El número de la etiqueta del equipo, como INV-ALM-000001.")]
    [InlineData(Rutas.Acceso, "Como SALA-02.")]
    [InlineData(Rutas.Salas, "Como SALA-06.")]
    public async Task Pagina_ExplicaSusCampos_SinListaDeErroresVacia(string ruta, string ayuda)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains(ayuda, html);
        Assert.DoesNotContain("data-valmsg-summary", html);
    }

    /// <summary>Con un formulario incompleto, la lista de errores sí aparece.</summary>
    [Theory]
    [InlineData(Rutas.Reposicion, "Falta el UUID de quien pide la reposición.")]
    public async Task Formulario_Incompleto_MuestraLaListaDeErrores(string ruta, string error)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await WebCliente.EnviarFormularioAsync(cliente, ruta, ruta, new Dictionary<string, string>());

        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains("data-valmsg-summary", html);
        Assert.Contains($"<li>{error}</li>", html);
    }

    /// <summary>La pantalla de inicio de sesión tampoco muestra una lista vacía.</summary>
    [Theory]
    [InlineData(Rutas.Login, "como qx-enfermeria-01.")]
    public async Task Login_ExplicaElUsuario_SinListaDeErroresVacia(string ruta, string ayuda)
    {
        using var cliente = factory.CrearCliente();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains(ayuda, html);
        Assert.DoesNotContain("data-valmsg-summary", html);
    }
}
