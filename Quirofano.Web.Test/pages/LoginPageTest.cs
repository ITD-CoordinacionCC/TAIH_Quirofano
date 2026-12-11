using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

public class LoginPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    [Theory]
    [InlineData(Rutas.Login, "/")]
    [InlineData("/Login?ReturnUrl=%2FIndex", "/Index")]
    [InlineData("/Login?ReturnUrl=https%3A%2F%2Fsitio-externo.example%2F", "/")]
    public async Task IniciarSesion_CredencialesValidas_AbreSesionConCookieSegura(string ruta, string destinoEsperado)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await WebCliente.IniciarSesionAsync(
            cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, ruta);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Equal(destinoEsperado, respuesta.Headers.Location!.OriginalString);
        var cookie = WebCliente.CookieDeSesion(respuesta)!.ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);

        using var inicio = await cliente.GetAsync(Rutas.Inicio);
        Assert.Equal(HttpStatusCode.OK, inicio.StatusCode);
        var html = await inicio.Content.ReadAsStringAsync();
        Assert.Contains(CuentasWebPrueba.Jefe, html);
        Assert.Contains("Jefe de quir", html);
    }

    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, "secreto-incorrecto", "El usuario o la contraseña no son válidos.")]
    [InlineData("prueba-web-no-existe", CuentasWebPrueba.SecretoJefe, "El usuario o la contraseña no son válidos.")]
    [InlineData(CuentasWebPrueba.Servicio, CuentasWebPrueba.SecretoServicio, "Esta cuenta no puede entrar a la interfaz del quirófano.")]
    [InlineData("", CuentasWebPrueba.SecretoJefe, "El usuario es obligatorio.")]
    [InlineData(CuentasWebPrueba.Jefe, "", "La contraseña es obligatoria.")]
    public async Task IniciarSesion_Rechazada_NoAbreSesion(string usuario, string contrasena, string mensajeEsperado)
    {
        using var cliente = factory.CrearCliente();

        using var respuesta = await WebCliente.IniciarSesionAsync(cliente, usuario, contrasena);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync()));
        Assert.Null(WebCliente.CookieDeSesion(respuesta));
        using var inicio = await cliente.GetAsync(Rutas.Inicio);
        Assert.Equal(HttpStatusCode.Redirect, inicio.StatusCode);
    }

    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task CerrarSesion_ConSesionAbierta_VuelveAPedirLogin(string usuario, string contrasena)
    {
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, contrasena);

        using var salir = await WebCliente.CerrarSesionAsync(cliente);

        Assert.Equal(HttpStatusCode.Redirect, salir.StatusCode);
        Assert.Equal(Rutas.Login, salir.Headers.Location!.OriginalString);
        using var inicio = await cliente.GetAsync(Rutas.Inicio);
        Assert.Equal(HttpStatusCode.Redirect, inicio.StatusCode);
    }
}
