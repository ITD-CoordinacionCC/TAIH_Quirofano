using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-08 desde la página del registro anestésico.</summary>
public class AnestesiaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>
    /// QX-08.1: el anestesiólogo elige su nombre, registra la anestesia con un medicamento y un
    /// evento (los renglones vacíos no se envían) y ve el folio de la nota en Expediente.
    /// </summary>
    [Theory]
    [InlineData(AnestesiaWebPrueba.ParaRegistrar, "REGIONAL", "3")]
    public async Task Registrar_DesdeLaPagina_MuestraLaNota(string folio, string tipo, string asa)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.AnestesiaDe(folio));
        Assert.Contains($"<option value=\"{AnestesiaWebPrueba.AnestesiologoUuid}\">{AnestesiaWebPrueba.NombreAnestesiologo}</option>", antes);

        using var respuesta = await RegistrarAsync(cliente, folio, Formulario(folio, tipo, asa, "2026-12-10T08:05"));

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se registró la anestesia de la cirugía {folio}; la nota anestésica quedó en Expediente con el folio EXP-DOC-{folio}-ANESTESICA.", html);
        Assert.Contains($"<dd class=\"col-sm-8\">{tipo}</dd>", html);
        Assert.Contains("2026-12-10 08:05 – sin registrar", html);
        Assert.Contains("Medicamento: Propofol, 150 mg, INTRAVENOSA", html);
        Assert.Contains("Evento 2026-12-10 08:10: Intubación sin complicaciones", html);
        Assert.DoesNotContain("Registrar anestesia", html);
    }

    /// <summary>QX-08.2: sin hora de inicio, con un tipo que no existe o con un medicamento incompleto se muestra el error.</summary>
    [Theory]
    [InlineData("SIN_INICIO", "La hora de inicio de la anestesia es obligatoria.")]
    [InlineData("TIPO", "El tipo de anestesia debe ser GENERAL, REGIONAL, LOCAL o SEDACION.")]
    [InlineData("MEDICAMENTO", "Cada medicamento lleva nombre")]
    public async Task Registrar_Rechazado_MuestraElError(string caso, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);
        var folio = AnestesiaWebPrueba.SinCambios;
        var formulario = Formulario(folio, caso == "TIPO" ? "TOTAL" : "GENERAL", "2", caso == "SIN_INICIO" ? "" : "2026-12-10T09:05");
        if (caso == "MEDICAMENTO")
        {
            formulario["Anestesia.Medicamentos[0].Via"] = "";
        }

        using var respuesta = await RegistrarAsync(cliente, folio, formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.Contains("Registrar anestesia", await WebCliente.LeerPaginaAsync(cliente, Rutas.AnestesiaDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error; programada, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.Anestesia, null)]
    [InlineData(Rutas.Anestesia + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Anestesia + "?folio=" + AnestesiaWebPrueba.Programada, "La anestesia se registra con la cirugía en preparación, en curso o terminada.")]
    public async Task Buscar_SinFolioNoExisteOProgramada(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Registrar anestesia", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el anestesiólogo registra: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Anestesia_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = AnestesiaWebPrueba.SinCambios;

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.AnestesiaDe(folio));
        using var respuesta = await RegistrarAsync(cliente, folio, Formulario(folio, "GENERAL", "2", "2026-12-10T09:05"));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>El formulario del registro anestésico exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.Anestesia, AnestesiaWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta, string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(Formulario(folio, "GENERAL", "2", "2026-12-10T09:05")));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("Registrar anestesia", await WebCliente.LeerPaginaAsync(cliente, Rutas.AnestesiaDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> RegistrarAsync(HttpClient cliente, string folio, Dictionary<string, string> formulario) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.AnestesiaDe(folio), Rutas.Anestesia, formulario);

    /// <summary>Un medicamento y un evento en el primer renglón; los otros dos renglones van vacíos.</summary>
    private static Dictionary<string, string> Formulario(string folio, string tipo, string asa, string horaInicio) => new()
    {
        ["Anestesia.FolioCirugia"] = folio,
        ["Anestesia.AnestesiologoUuid"] = AnestesiaWebPrueba.AnestesiologoUuid,
        ["Anestesia.TipoAnestesia"] = tipo,
        ["Anestesia.ClasificacionAsa"] = asa,
        ["Anestesia.HoraInicio"] = horaInicio,
        ["Anestesia.HoraFin"] = "",
        ["Anestesia.Medicamentos[0].Nombre"] = "Propofol",
        ["Anestesia.Medicamentos[0].Dosis"] = "150 mg",
        ["Anestesia.Medicamentos[0].Via"] = "INTRAVENOSA",
        ["Anestesia.Medicamentos[1].Nombre"] = "",
        ["Anestesia.Medicamentos[1].Dosis"] = "",
        ["Anestesia.Medicamentos[1].Via"] = "",
        ["Anestesia.Eventos[0].Hora"] = "2026-12-10T08:10",
        ["Anestesia.Eventos[0].Descripcion"] = "Intubación sin complicaciones",
        ["Anestesia.Eventos[1].Hora"] = "",
        ["Anestesia.Eventos[1].Descripcion"] = "",
    };
}
