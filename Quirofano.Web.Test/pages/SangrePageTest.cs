using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-11 desde la página de sangre urgente.</summary>
public class SangrePageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-11.1: el anestesiólogo pide sangre urgente y ve el pedido con el folio de Banco de Sangre.</summary>
    [Theory]
    [InlineData(SangreWebPrueba.ParaPedir, "PLAQUETAS", "3")]
    public async Task Pedir_DesdeLaPagina_MuestraElPedido(string folio, string componente, string unidades)
    {
        using var cliente = await ClienteConSesionAsync();
        Assert.Contains("Tiene reserva de sangre en Banco de Sangre.", await WebCliente.LeerPaginaAsync(cliente, Rutas.SangreDe(folio)));

        using var respuesta = await PedirAsync(cliente, folio, componente, unidades);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se pidieron {unidades} unidades de {componente} para la cirugía {folio}; folio de Banco de Sangre SOL-ADIC-", html);
        Assert.Contains($"2026-12-10 02:00: {unidades} de {componente}, folio SOL-ADIC-", html);
    }

    /// <summary>QX-11.2: sin unidades, con 0 o sin la cirugía, la página muestra el error y no queda ningún pedido.</summary>
    [Theory]
    [InlineData("", "Las unidades son obligatorias y deben ir de 1 a 20.")]
    [InlineData("0", "Las unidades son obligatorias y deben ir de 1 a 20.")]
    [InlineData(null, "Falta la cirugía.")]
    public async Task Pedir_Rechazado_MuestraElError(string? unidades, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = SangreWebPrueba.SinCambios;

        using var respuesta = await PedirAsync(cliente, unidades is null ? "" : folio, "PLAQUETAS", unidades ?? "1", folio);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("folio SOL-ADIC-", await WebCliente.LeerPaginaAsync(cliente, Rutas.SangreDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error; sin reserva, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.Sangre, null)]
    [InlineData(Rutas.Sangre + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Sangre + "?folio=" + SangreWebPrueba.SinReserva, "No tiene reserva de sangre en Banco de Sangre.")]
    public async Task Buscar_SinFolioNoExisteOSinReserva(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Pedir sangre urgente", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el anestesiólogo pide sangre: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Sangre_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.SangreDe(SangreWebPrueba.SinCambios));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.DoesNotContain("Pedir sangre urgente", html);
    }

    /// <summary>El formulario del pedido exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(SangreWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Sangre, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Pedido.FolioCirugia"] = folio,
            ["Pedido.Componente"] = "PLAQUETAS",
            ["Pedido.Unidades"] = "1",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("folio SOL-ADIC-", await WebCliente.LeerPaginaAsync(cliente, Rutas.SangreDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario = CuentasWebPrueba.Sangre, string secreto = CuentasWebPrueba.SecretoSangre)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    /// <summary>El token se toma de la página de <paramref name="folioPagina"/>, o de la de <paramref name="folio"/>.</summary>
    private static Task<HttpResponseMessage> PedirAsync(HttpClient cliente, string folio, string componente, string unidades, string? folioPagina = null) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.SangreDe(folioPagina ?? folio), Rutas.Sangre, new Dictionary<string, string>
        {
            ["Pedido.FolioCirugia"] = folio,
            ["Pedido.Componente"] = componente,
            ["Pedido.Unidades"] = unidades,
        });
}
