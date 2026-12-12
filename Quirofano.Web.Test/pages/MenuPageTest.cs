using System.Net;
using System.Text.RegularExpressions;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>El menú agrupado por etapas, según el rol de la sesión, y el recorrido del inicio.</summary>
public partial class MenuPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>Cada rol ve en el menú sus páginas y ninguna otra, con el nombre de su rol junto al usuario.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, "Jefe de quirófano",
        "/Solicitudes /Cirugias/Programa /Cirugias/Equipo /Cirugias/Verificacion /Salas /Salas/Acceso /Salas/Bitacora /Salas/Reposicion /Cirugias/Programacion")]
    [InlineData(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano, "Cirujano",
        "/Solicitudes /Cirugias/Programa /Cirugias/Imagen /Cirugias/Incidencias /Cirugias/NotaPostoperatoria /Salas /Salas/Acceso")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, "Anestesiólogo",
        "/Cirugias/Programa /Cirugias/Verificacion /Cirugias/Medicamentos /Cirugias/Sangre /Cirugias/Anestesia /Cirugias/Incidencias /Salas /Salas/Acceso")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, "Enfermería quirúrgica",
        "/Cirugias/Programa /Cirugias/Verificacion /Cirugias/CirugiaSegura /Cirugias/Consumos /Cirugias/Incidencias /Cirugias/Entrega /Salas /Salas/Acceso /Salas/Bitacora")]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, "Limpieza",
        "/Cirugias/Programa /Salas /Salas/Acceso /Salas/Bitacora")]
    public async Task Menu_SegunElRol_MuestraSoloSusPaginas(string usuario, string secreto, string rol, string paginas)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Inicio);

        var enlaces = EnlaceDelMenu().Matches(html).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(paginas.Split(' '), enlaces);
        // El estilo aislado del layout agrega un atributo propio a cada etiqueta.
        Assert.Matches($"{usuario} · <strong[^>]*>{rol}</strong>", html);
    }

    /// <summary>El inicio explica todos los pasos, pero solo enlaza los que el rol puede hacer.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, "/Cirugias/Equipo", "/Cirugias/Anestesia")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, "/Cirugias/Anestesia", "/Cirugias/Equipo")]
    public async Task Inicio_ExplicaElRecorrido_ConEnlacesDeSuRol(string usuario, string secreto, string enlazada, string sinEnlace)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Inicio);

        Assert.Contains("Recorrido de una cirugía", html);
        Assert.Contains("Equipo quirúrgico", html);
        Assert.Contains("Registro anestésico", html);
        Assert.Contains($"<a class=\"fw-semibold\" href=\"{enlazada}\">", html);
        Assert.DoesNotContain($"href=\"{sinEnlace}\"", html);
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    [GeneratedRegex("<a class=\"dropdown-item\" href=\"([^\"]+)\">")]
    private static partial Regex EnlaceDelMenu();
}
