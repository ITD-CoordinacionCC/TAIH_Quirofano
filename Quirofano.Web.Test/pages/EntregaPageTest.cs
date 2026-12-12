using Quirofano.Api.Test.Helpers;
using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-13 desde la página de entrega a recuperación.</summary>
public class EntregaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    private const string Indicaciones = "Ayuno 6 horas, vigilar herida quirúrgica";

    /// <summary>QX-13.1: la circulante elige a la circulante del equipo por su nombre, entrega y ve el ingreso de Piso.</summary>
    [Theory]
    [InlineData(EntregaWebPrueba.ParaEntregar, "SEDACION")]
    public async Task Entregar_DesdeLaPagina_MuestraElIngreso(string folio, string tipoAnestesia)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.EntregaDe(folio));
        Assert.Contains($"<option value=\"{EntregaWebPrueba.CirculanteUuid}\">{EntregaWebPrueba.NombreCirculante}</option>", antes);
        Assert.Contains($"<option>{tipoAnestesia}</option>", antes);

        using var respuesta = await EntregarAsync(cliente, folio, tipoAnestesia, Indicaciones, EntregaWebPrueba.CirculanteUuid);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"El paciente de la cirugía {folio} se entregó a Piso con el ingreso PH-ING-", html);
        Assert.Contains($"<dd class=\"col-sm-8\">PH-RC-{folio}</dd>", html);
        Assert.Contains($"<dd class=\"col-sm-8\">{tipoAnestesia}</dd>", html);
        Assert.Contains($"2026-12-10 02:00 · {TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}", html);
        Assert.DoesNotContain("Entregar a Piso", html);
    }

    /// <summary>Datos incompletos o una cirugía que no está terminada muestran el error y no se entrega.</summary>
    [Theory]
    [InlineData(EntregaWebPrueba.SinCambios, "GENERAL", "", EntregaWebPrueba.CirculanteUuid, "Las indicaciones postoperatorias son obligatorias.")]
    [InlineData(EntregaWebPrueba.SinCambios, "TOTAL", Indicaciones, EntregaWebPrueba.CirculanteUuid, "El tipo de anestesia debe ser GENERAL, REGIONAL, LOCAL o SEDACION.")]
    [InlineData(EntregaWebPrueba.SinCambios, "GENERAL", Indicaciones, "0193a5b0-0000-7000-8000-00000000e132", "no es circulante del equipo de la cirugía QX-W-1302.")]
    [InlineData(EntregaWebPrueba.EnCurso, "GENERAL", Indicaciones, EntregaWebPrueba.CirculanteUuid, "La cirugía QX-W-1303 está EN_CURSO")]
    public async Task Entregar_Rechazada_MuestraElError(string folio, string tipoAnestesia, string indicaciones, string persona, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        using var respuesta = await EntregarAsync(cliente, folio, tipoAnestesia, indicaciones, persona);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("Ingreso en Piso", await WebCliente.LeerPaginaAsync(cliente, Rutas.EntregaDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error de la API; en curso, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.Entrega, null)]
    [InlineData(Rutas.Entrega + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Entrega + "?folio=" + EntregaWebPrueba.EnCurso, "La cirugía debe estar terminada para entregar al paciente.")]
    public async Task Buscar_SinFolioNoExisteOEnCurso(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Entregar a Piso", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo la circulante entrega: al jefe la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task Entrega_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = EntregaWebPrueba.SinCambios;

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.EntregaDe(folio));
        using var respuesta = await EntregarAsync(cliente, folio, "GENERAL", Indicaciones, EntregaWebPrueba.CirculanteUuid);

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>El formulario de la entrega exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.Entrega, EntregaWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta, string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(Formulario(folio, "GENERAL", Indicaciones, EntregaWebPrueba.CirculanteUuid)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("Ingreso en Piso", await WebCliente.LeerPaginaAsync(cliente, Rutas.EntregaDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> EntregarAsync(
        HttpClient cliente, string folio, string tipoAnestesia, string indicaciones, string persona) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.EntregaDe(folio), Rutas.Entrega, Formulario(folio, tipoAnestesia, indicaciones, persona));

    private static Dictionary<string, string> Formulario(string folio, string tipoAnestesia, string indicaciones, string persona) => new()
    {
        ["Entrega.FolioCirugia"] = folio,
        ["Entrega.TipoAnestesia"] = tipoAnestesia,
        ["Entrega.IndicacionesPostoperatorias"] = indicaciones,
        ["Entrega.EntregadoPorUuid"] = persona,
    };
}
