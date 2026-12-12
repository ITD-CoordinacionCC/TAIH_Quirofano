using Quirofano.Api.Test.Helpers;
using System.Net;
using System.Text.RegularExpressions;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-15 desde la página de la bitácora.</summary>
public class BitacoraPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>
    /// QX-15.1 y QX-15.4: limpieza registra la limpieza de una sala; la página lo confirma con el
    /// estado en que quedó y la muestra en el reporte de hoy.
    /// </summary>
    [Theory]
    [InlineData(BitacoraWebPrueba.SalaLimpieza, "LIMPIEZA_RUTINA", "Antes de la primera cirugía")]
    public async Task Registrar_Limpieza_ApareceEnElReporte(string claveSala, string tipo, string observaciones)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, tipo, claveSala, observaciones);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, $"{Rutas.Bitacora}?claveSala={claveSala}");
        Assert.Contains($"Se registró {tipo} a las 02:00; quedó EN_LIMPIEZA.", html);
        Assert.Contains(observaciones, html);
        Assert.Contains(TokenSeguridad.Personal(CuentasWebPrueba.Limpieza), html);
    }

    /// <summary>QX-15.3 y QX-15.5: sin tipo, sin sala o con la sala en uso, la página muestra el error y no registra nada.</summary>
    [Theory]
    [InlineData("", BitacoraWebPrueba.SalaEnUso, "Elige el tipo de acción.")]
    [InlineData("LIMPIEZA_RUTINA", "", "La limpieza necesita la clave de la sala, de hasta 10 caracteres.")]
    [InlineData("LIMPIEZA_A_FONDO", BitacoraWebPrueba.SalaEnUso, "La sala SALA-WC15 está en uso: no se puede registrar su limpieza.")]
    public async Task Registrar_Invalida_MuestraElError(string tipo, string claveSala, string error)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, tipo, claveSala, string.Empty);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(error, await WebCliente.LeerAsync(respuesta));
        Assert.Contains("No hay acciones el 2026-12-10 con esos filtros.",
            await WebCliente.LeerPaginaAsync(cliente, $"{Rutas.Bitacora}?claveSala={BitacoraWebPrueba.SalaEnUso}"));
    }

    /// <summary>QX-15.6: el reporte de un día, en orden, por sala, equipo o tipo; sin acciones, el aviso.</summary>
    [Theory]
    [InlineData("", "", "", new[] { "<td>LIMPIEZA_A_FONDO</td>", "<td>ALM-EQ-MONITOR (INV-ALM-800001)</td>", "<td>FIN_LIMPIEZA</td>" })]
    [InlineData(BitacoraWebPrueba.SalaReporte, "", "", new[] { "<td>LIMPIEZA_A_FONDO</td>", "<td>FIN_LIMPIEZA</td>" })]
    [InlineData("", "INV-ALM-800001", "", new[] { "<td>FALLA_EQUIPO</td>" })]
    [InlineData("", "", "FIN_LIMPIEZA", new[] { "<td>FIN_LIMPIEZA</td>" })]
    [InlineData("", "", "ESTERILIZACION", new[] { "No hay acciones el 2026-11-20 con esos filtros." })]
    public async Task Consultar_PorSalaEquipoOTipo(string claveSala, string equipo, string tipo, string[] esperados)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(
            cliente, $"{Rutas.Bitacora}?fecha={BitacoraWebPrueba.FechaReporte}&claveSala={claveSala}&equipo={equipo}&tipo={tipo}");

        var posiciones = esperados.Select(e => html.IndexOf(e, StringComparison.Ordinal)).ToList();
        Assert.All(posiciones, p => Assert.True(p >= 0));
        Assert.Equal(posiciones.Order().ToList(), posiciones);
        Assert.Equal(esperados.Count(e => e.StartsWith("<td>", StringComparison.Ordinal)), Regex.Count(html, @"<tr>\s*<td>"));
    }

    /// <summary>Con una fecha no válida, la página muestra el error de la API.</summary>
    [Theory]
    [InlineData("?fecha=2026-02-30", "La fecha es obligatoria y debe ir como yyyy-MM-dd.")]
    public async Task Consultar_FechaInvalida_MuestraElError(string consulta, string error)
    {
        using var cliente = await ClienteConSesionAsync();

        Assert.Contains(error, await WebCliente.LeerPaginaAsync(cliente, Rutas.Bitacora + consulta));
    }

    [Theory]
    [InlineData(BitacoraWebPrueba.SalaSinToken)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string claveSala)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Accion.Tipo"] = "LIMPIEZA_RUTINA",
            ["Accion.ClaveSala"] = claveSala,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("No hay acciones el 2026-12-10 con esos filtros.",
            await WebCliente.LeerPaginaAsync(cliente, $"{Rutas.Bitacora}?claveSala={claveSala}"));
    }

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string tipo, string claveSala, string observaciones) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Bitacora, Rutas.Bitacora, new Dictionary<string, string>
        {
            ["Accion.Tipo"] = tipo,
            ["Accion.ClaveSala"] = claveSala,
            ["Accion.ClaveArticulo"] = string.Empty,
            ["Accion.NumeroInventario"] = string.Empty,
            ["Accion.Observaciones"] = observaciones,
        });

    private async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
