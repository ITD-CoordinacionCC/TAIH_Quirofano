using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-09 desde la página de la nota postoperatoria.</summary>
public class NotaPostoperatoriaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>
    /// QX-09.1: el cirujano ve las cuentas del conteo, elige su nombre, registra la nota con una
    /// pieza a patología (las vacías no se envían) y ve el folio de la nota en Expediente.
    /// </summary>
    [Theory]
    [InlineData(NotaWebPrueba.ParaRegistrar)]
    public async Task Registrar_DesdeLaPagina_MuestraLaNota(string folio)
    {
        using var cliente = await ClienteConSesionAsync();
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.NotaDe(folio));
        Assert.Contains($"<option value=\"{NotaWebPrueba.CirujanoUuid}\">{NotaWebPrueba.NombreCirujano}</option>", antes);
        Assert.Contains("Cuenta de gasas: correcta. Cuenta de instrumental: correcta.", antes);

        using var respuesta = await RegistrarAsync(cliente, folio, Formulario(folio));

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se registró la nota postoperatoria de la cirugía {folio}; quedó en Expediente con el folio EXP-DOC-{folio}-POSTOP.", html);
        Assert.Contains("<dd class=\"col-sm-8\">Apéndice inflamado sin perforación</dd>", html);
        Assert.Contains("<dd class=\"col-sm-8\">50 ml</dd>", html);
        Assert.Contains("Pieza a patología: Apéndice cecal", html);
        Assert.DoesNotContain("Registrar nota", html);
    }

    /// <summary>
    /// QX-09.2: la página señala cada dato que le falta a la nota y conserva lo capturado para que el
    /// cirujano lo complete; un sangrado fuera de rango también se señala.
    /// </summary>
    [Theory]
    [InlineData("hallazgos", "", "Faltan los hallazgos.")]
    [InlineData("complicaciones", "", "Faltan las complicaciones; si no hubo, escribe Ninguna.")]
    [InlineData("sangrado", "", "Falta el sangrado en mililitros.")]
    [InlineData("sangrado", "20001", "El sangrado debe ser de 0 a 20000 mililitros.")]
    public async Task Registrar_Incompleta_SenalaLoQueFalta(string campo, string valor, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = NotaWebPrueba.SinCambios;
        var formulario = Formulario(folio);
        formulario[campo switch { "hallazgos" => "Nota.Hallazgos", "complicaciones" => "Nota.Complicaciones", _ => "Nota.SangradoMl" }] = valor;

        using var respuesta = await RegistrarAsync(cliente, folio, formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains(mensajeEsperado, html);
        Assert.Contains("value=\"Apendicectomía\"", html);
        Assert.Contains("value=\"Apéndice cecal\"", html);
        Assert.Contains("Registrar nota", await WebCliente.LeerPaginaAsync(cliente, Rutas.NotaDe(folio)));
    }

    /// <summary>
    /// Sin folio solo se ve la búsqueda; con un folio que no existe, el error; en curso o
    /// programada, el aviso y las cuentas del conteo, si lo hay.
    /// </summary>
    [Theory]
    [InlineData(Rutas.Nota, null)]
    [InlineData(Rutas.Nota + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Nota + "?folio=" + NotaWebPrueba.EnCurso, "Cuenta de gasas: no cuadra. Cuenta de instrumental: correcta.")]
    [InlineData(Rutas.Nota + "?folio=" + NotaWebPrueba.Programada, "Cuenta de gasas: sin conteo. Cuenta de instrumental: sin conteo.")]
    public async Task Buscar_SinFolioNoExisteOSinTerminar(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Registrar nota", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el cirujano registra: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Nota_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = NotaWebPrueba.SinCambios;

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.NotaDe(folio));
        using var respuesta = await RegistrarAsync(cliente, folio, Formulario(folio));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>El formulario de la nota exige el token antifalsificación; sin la cirugía, la página lo señala.</summary>
    [Theory]
    [InlineData(NotaWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenOSinCirugia(string folio)
    {
        using var cliente = await ClienteConSesionAsync();
        var sinCirugia = Formulario(folio);
        sinCirugia["Nota.FolioCirugia"] = "";

        using var sinToken = await cliente.PostAsync(Rutas.Nota, new FormUrlEncodedContent(Formulario(folio)));
        using var vacia = await RegistrarAsync(cliente, folio, sinCirugia);

        Assert.Equal(HttpStatusCode.BadRequest, sinToken.StatusCode);
        Assert.Contains("Falta la cirugía.", await WebCliente.LeerAsync(vacia));
        Assert.Contains("Registrar nota", await WebCliente.LeerPaginaAsync(cliente, Rutas.NotaDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario = CuentasWebPrueba.Nota, string secreto = CuentasWebPrueba.SecretoNota)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> RegistrarAsync(HttpClient cliente, string folio, Dictionary<string, string> formulario) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.NotaDe(folio), Rutas.Nota, formulario);

    /// <summary>Nota completa con una pieza en el primer renglón; las otras van vacías.</summary>
    private static Dictionary<string, string> Formulario(string folio) => new()
    {
        ["Nota.FolioCirugia"] = folio,
        ["Nota.CirujanoUuid"] = NotaWebPrueba.CirujanoUuid,
        ["Nota.ProcedimientoRealizado"] = "Apendicectomía",
        ["Nota.Hallazgos"] = "Apéndice inflamado sin perforación",
        ["Nota.SangradoMl"] = "50",
        ["Nota.Complicaciones"] = "Ninguna",
        ["Nota.PiezasPatologia[0]"] = "Apéndice cecal",
        ["Nota.PiezasPatologia[1]"] = "",
        ["Nota.PiezasPatologia[2]"] = "",
    };
}
