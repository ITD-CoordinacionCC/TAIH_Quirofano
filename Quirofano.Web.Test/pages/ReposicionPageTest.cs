using System.Net;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-18 desde la página de reposición.</summary>
public class ReposicionPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-18.1: el jefe pide la reposición; Almacén recibe el artículo y la página muestra el folio que regresó.</summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000002801", "ALM-GASA-10X10", "200", "PIEZA")]
    public async Task Pedir_AlmacenLoRecibe_MuestraElFolio(string solicitante, string clave, string cantidad, string unidad)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, solicitante, clave, cantidad, unidad);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Reposicion);
        var articulo = Assert.Single(ModulosFalsos.RequisicionesAlmacen[solicitante].GetProperty("articulos").EnumerateArray());
        Assert.Equal(clave, articulo.GetProperty("claveArticulo").GetString());
        Assert.Equal(int.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture), articulo.GetProperty("cantidad").GetInt32());
        var folio = $"ALM-REQ-{ModulosFalsos.RequisicionesAlmacen[solicitante].GetProperty("claveOrigen").GetString()}";
        Assert.Contains($"Almacén recibió el pedido con el folio {folio} (RECIBIDA).", html);
    }

    /// <summary>QX-18.2: sin artículos, con cantidad no mayor a 0 o sin quien pide, la página muestra el error y Almacén no recibe nada.</summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000002811", "", "", "", "El pedido necesita entre 1 y 50 artículos.")]
    [InlineData("0193a5b0-0000-7000-8000-000000002812", "ALM-GASA-10X10", "0", "PIEZA", "La cantidad de cada artículo debe ser mayor a 0 y no pasar de 9999.")]
    [InlineData("", "ALM-GASA-10X10", "3", "PIEZA", "Falta el UUID de quien pide la reposición.")]
    public async Task Pedir_Invalido_MuestraElError(string solicitante, string clave, string cantidad, string unidad, string error)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, solicitante, clave, cantidad, unidad);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains(error, html);
        Assert.Equal(clave.Length > 0, html.Contains($"value=\"{clave}\"", StringComparison.Ordinal));
        Assert.False(ModulosFalsos.RequisicionesAlmacen.ContainsKey(solicitante));
    }

    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000002821")]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string solicitante)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Reposicion, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Requisicion.SolicitanteUuid"] = solicitante,
            ["Requisicion.Articulos[0].ClaveArticulo"] = "ALM-GASA-10X10",
            ["Requisicion.Articulos[0].Cantidad"] = "5",
            ["Requisicion.Articulos[0].Unidad"] = "PIEZA",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.False(ModulosFalsos.RequisicionesAlmacen.ContainsKey(solicitante));
    }

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string solicitante, string clave, string cantidad, string unidad) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Reposicion, Rutas.Reposicion, new Dictionary<string, string>
        {
            ["Requisicion.SolicitanteUuid"] = solicitante,
            ["Requisicion.Articulos[0].ClaveArticulo"] = clave,
            ["Requisicion.Articulos[0].Cantidad"] = cantidad,
            ["Requisicion.Articulos[0].Unidad"] = unidad,
            ["Requisicion.Articulos[1].ClaveArticulo"] = string.Empty,
            ["Requisicion.Articulos[1].Cantidad"] = string.Empty,
            ["Requisicion.Articulos[1].Unidad"] = string.Empty,
        });

    private async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
