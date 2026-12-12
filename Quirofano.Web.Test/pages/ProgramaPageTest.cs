using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-19 desde la página del programa del día.</summary>
public class ProgramaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-19.1: el personal ve las cirugías del día por sala y estado, en orden; sin cirugías, el aviso.</summary>
    [Theory]
    [InlineData("", "", new[] { ProgramaDiaWebPrueba.Primera, ProgramaDiaWebPrueba.Suspendida }, null)]
    [InlineData(ProgramaDiaWebPrueba.SalaB, "", new[] { ProgramaDiaWebPrueba.Suspendida }, ProgramaDiaWebPrueba.Primera)]
    [InlineData("", "PROGRAMADA", new[] { ProgramaDiaWebPrueba.Primera }, ProgramaDiaWebPrueba.Suspendida)]
    [InlineData(ProgramaDiaWebPrueba.SalaA, "SUSPENDIDA", new string[0], ProgramaDiaWebPrueba.Primera)]
    public async Task Consultar_PorSalaYEstado_MuestraLasCirugias(string claveSala, string estado, string[] folios, string? ausente)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(
            cliente, $"{Rutas.Programa}?fecha={ProgramaDiaWebPrueba.Fecha}&claveSala={claveSala}&estado={estado}");

        var posiciones = folios.Select(f => html.IndexOf(f, StringComparison.Ordinal)).ToList();
        Assert.All(posiciones, p => Assert.True(p >= 0));
        Assert.All(folios, f => Assert.Contains($"<a href=\"/Cirugias/Ficha?folio={f}\">{f}</a>", html));
        Assert.Equal(posiciones.Order().ToList(), posiciones);
        if (ausente is not null)
        {
            Assert.DoesNotContain(ausente, html);
        }

        Assert.Equal(folios.Length == 0, html.Contains($"No hay cirugías el {ProgramaDiaWebPrueba.Fecha} con esos filtros."));
    }

    /// <summary>QX-19.1: sin fecha, la página muestra el programa de hoy; con una fecha no válida, el error.</summary>
    [Theory]
    [InlineData("", "value=\"2026-12-10\"")]
    [InlineData("?fecha=2026-02-30", "La fecha es obligatoria y debe ir como yyyy-MM-dd.")]
    public async Task Consultar_SinFechaOInvalida(string consulta, string esperado)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.GetAsync(Rutas.Programa + consulta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(esperado, await WebCliente.LeerAsync(respuesta));
    }

    private async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
