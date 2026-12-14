using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Npgsql;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-18 desde la página de reposición.</summary>
public class ReposicionPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>Solo la mandan los casos que no deben llegar a Almacén.</summary>
    private const string ClaveQueNoDebeLlegar = "ALM-T-WEB-INVALIDA";

    /// <summary>
    /// QX-18.1: el jefe pide la reposición; Almacén recibe el artículo y la página muestra el folio
    /// que regresó. Quien pide es la persona de la sesión: no hay campo para escribirlo, y uno mandado
    /// a mano no cuenta.
    /// </summary>
    [Theory]
    [InlineData(null, "GAS-EST-10X10", "5")]
    [InlineData("0193a5b0-0000-7000-8000-000000002801", "ALM-GASA-10X10", "200")]
    public async Task Pedir_AlmacenLoRecibe_MuestraElFolio(string? solicitanteAjeno, string clave, string cantidad)
    {
        using var cliente = await ClienteConSesionAsync();
        Assert.DoesNotContain("SolicitanteUuid", await WebCliente.LeerPaginaAsync(cliente, Rutas.Reposicion));

        using var respuesta = await EnviarAsync(cliente, clave, cantidad, solicitanteAjeno);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Reposicion);
        var folio = Regex.Match(html, @"Almacén recibió el pedido con el folio ALM-SOL-([0-9a-f-]{36})\.");
        Assert.True(folio.Success);
        using var enviada = JsonDocument.Parse(Assert.Single(ModulosFalsos.SolicitudesAlmacen[folio.Groups[1].Value]));
        var partida = Assert.Single(enviada.RootElement.GetProperty("partidas").EnumerateArray());
        Assert.Equal(clave, partida.GetProperty("clave").GetString());
        Assert.Equal(int.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture), partida.GetProperty("cantidad").GetInt32());
        Assert.Equal(TokenSeguridad.Personal(CuentasWebPrueba.Jefe), await SolicitanteGuardadoAsync($"ALM-SOL-{folio.Groups[1].Value}"));
    }

    /// <summary>QX-18.2: sin artículos o con cantidad no mayor a 0, la página muestra el error y Almacén no recibe nada.</summary>
    [Theory]
    [InlineData("", "", "El pedido necesita entre 1 y 50 artículos.")]
    [InlineData(ClaveQueNoDebeLlegar, "0", "La cantidad de cada artículo debe ser mayor a 0 y no pasar de 9999.")]
    public async Task Pedir_Invalido_MuestraElError(string clave, string cantidad, string error)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, clave, cantidad);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains(error, html);
        Assert.Equal(clave.Length > 0, html.Contains($"value=\"{clave}\"", StringComparison.Ordinal));
        AfirmarQueNoLlegoAAlmacen();
    }

    [Theory]
    [InlineData("5")]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string cantidad)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Reposicion, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Requisicion.Articulos[0].ClaveArticulo"] = ClaveQueNoDebeLlegar,
            ["Requisicion.Articulos[0].Cantidad"] = cantidad,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        AfirmarQueNoLlegoAAlmacen();
    }

    private static void AfirmarQueNoLlegoAAlmacen() =>
        Assert.DoesNotContain(ModulosFalsos.PeticionesAlmacen, cuerpo => cuerpo.Contains(ClaveQueNoDebeLlegar, StringComparison.Ordinal));

    private static async Task<string> SolicitanteGuardadoAsync(string folio)
    {
        await using var conexion = new NpgsqlConnection(await BaseDatosPruebas.PrepararAsync(CuentasWebPrueba.BaseDatos, string.Empty));
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand("SELECT solicitante_uuid FROM requisiciones_almacen WHERE folio_almacen = @folio", conexion);
        comando.Parameters.AddWithValue("folio", folio);
        return ((Guid)(await comando.ExecuteScalarAsync())!).ToString();
    }

    private static Task<HttpResponseMessage> EnviarAsync(
        HttpClient cliente, string clave, string cantidad, string? solicitanteAjeno = null) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Reposicion, Rutas.Reposicion, new Dictionary<string, string>
        {
            ["Requisicion.SolicitanteUuid"] = solicitanteAjeno ?? string.Empty,
            ["Requisicion.Articulos[0].ClaveArticulo"] = clave,
            ["Requisicion.Articulos[0].Cantidad"] = cantidad,
            ["Requisicion.Articulos[1].ClaveArticulo"] = string.Empty,
            ["Requisicion.Articulos[1].Cantidad"] = string.Empty,
        });

    private async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
