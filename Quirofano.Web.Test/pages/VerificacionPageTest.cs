using System.Net;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-06 desde la página de verificación preoperatoria.</summary>
public class VerificacionPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    private static readonly List<string> Puntos =
    [
        "CONSENTIMIENTO_QUIRURGICO_FIRMADO", "CONSENTIMIENTO_ANESTESICO_FIRMADO", "AYUNO_CUMPLIDO", "ALERGIAS_REVISADAS",
        "MEDICAMENTOS_REVISADOS", "ESTUDIOS_PREOPERATORIOS_REVISADOS", "SITIO_QUIRURGICO_MARCADO",
    ];

    /// <summary>QX-06.1: el jefe asigna a la circulante como encargada y la página la muestra.</summary>
    [Theory]
    [InlineData(VerificacionWebPrueba.ParaAsignar, CuentasWebPrueba.Circulante)]
    public async Task AsignarEncargado_DesdeLaPagina_LoMuestra(string folio, string usuario)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Contains("sin asignar", await WebCliente.LeerPaginaAsync(cliente, Rutas.VerificacionDe(folio)));

        using var respuesta = await WebCliente.EnviarFormularioAsync(
            cliente, Rutas.VerificacionDe(folio), Rutas.AsignarEncargado, Encargado(folio, TokenSeguridad.Personal(usuario)));

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se asignó el encargado de la verificación de {folio}.", html);
        Assert.Contains($"Encargado: <strong>{VerificacionWebPrueba.NombreCirculante}</strong>", html);
    }

    /// <summary>
    /// QX-06.2 a QX-06.6: la encargada ve lo que responden los otros módulos, contesta los puntos y
    /// registra; con todo cumplido es apta y con un No se suspende con su motivo.
    /// </summary>
    [Theory]
    [InlineData(VerificacionWebPrueba.Apta, "", "APTA", "EN_PREPARACION", null)]
    [InlineData(VerificacionWebPrueba.NoApta, "AYUNO_CUMPLIDO", "NO_APTA", "SUSPENDIDA", "Puntos no cumplidos: AYUNO_CUMPLIDO.")]
    public async Task Verificar_DesdeLaPagina_MuestraElResultado(
        string folio, string noCumplido, string resultado, string estado, string? motivo)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.VerificacionDe(folio));
        Assert.Contains(ModulosFalsos.NombrePaciente, antes);
        Assert.Contains("Alergia: Penicilina (Urticaria, MODERADA)", antes);
        Assert.Contains("Diagnóstico: K35.8 Apendicitis aguda (2026-12-05)", antes);
        Assert.Contains("ERITROCITOS: 6 unidades disponibles", antes);

        using var respuesta = await WebCliente.EnviarFormularioAsync(
            cliente, Rutas.VerificacionDe(folio), Rutas.Verificar, Respuestas(folio, noCumplido, Puntos.Count));

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Verificación de {folio}: {resultado}. La cirugía quedó {estado}.", html);
        Assert.Contains($"Última verificación: <strong>{resultado}</strong>, por {TokenSeguridad.Personal(CuentasWebPrueba.Circulante)} el 2026-12-10 02:00.", html);
        Assert.DoesNotContain("handler=Verificar", html);
        var siguiente = resultado == "APTA"
            ? $"href=\"/Cirugias/CirugiaSegura?folio={folio}\">Siguiente paso: Fase de entrada</a>"
            : "La cirugía está <strong>SUSPENDIDA</strong>";
        Assert.Contains(siguiente, html);
        if (motivo is not null)
        {
            Assert.Contains(motivo, html);
        }
    }

    /// <summary>QX-06.1 y QX-06.9: un encargado inválido o puntos sin contestar muestran el error y no cambian nada.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, "Encargado", "0193a5b0-0000-7000-8000-000000007499", "El encargado debe ser del equipo de la cirugía")]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, "Encargado", "", "Elige al encargado.")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, "Verificar", "1", "SITIO_QUIRURGICO_MARCADO")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, "Verificar", "", "Falta la cirugía.")]
    public async Task Formulario_Rechazado_MuestraElError(string usuario, string secreto, string accion, string valor, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = VerificacionWebPrueba.SinCambios;
        var formulario = accion == "Encargado"
            ? Encargado(folio, valor)
            : valor.Length == 0 ? Respuestas(string.Empty, string.Empty, Puntos.Count) : Respuestas(folio, string.Empty, Puntos.Count - int.Parse(valor));
        var ruta = accion == "Encargado" ? Rutas.AsignarEncargado : Rutas.Verificar;

        using var respuesta = await WebCliente.EnviarFormularioAsync(cliente, Rutas.VerificacionDe(folio), ruta, formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.VerificacionDe(folio));
        Assert.Contains($"Encargado: <strong>{VerificacionWebPrueba.NombreCirculante}</strong>", html);
        Assert.DoesNotContain("Última verificación", html);
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error de la API.</summary>
    [Theory]
    [InlineData(Rutas.Verificacion, null)]
    [InlineData(Rutas.Verificacion + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    public async Task Buscar_SinFolioONoExiste(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("handler=Encargado", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el jefe asigna al encargado: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task AsignarEncargado_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = VerificacionWebPrueba.SinCambios;

        using var respuesta = await WebCliente.EnviarFormularioAsync(
            cliente, Rutas.VerificacionDe(folio), Rutas.AsignarEncargado, Encargado(folio, TokenSeguridad.Personal(CuentasWebPrueba.Circulante)));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>Los formularios de la verificación exigen el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.AsignarEncargado)]
    [InlineData(Rutas.Verificar)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var folio = VerificacionWebPrueba.SinCambios;

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(Respuestas(folio, string.Empty, Puntos.Count)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("Última verificación", await WebCliente.LeerPaginaAsync(cliente, Rutas.VerificacionDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Dictionary<string, string> Encargado(string folio, string usuario) => new()
    {
        ["Encargado.FolioCirugia"] = folio,
        ["Encargado.PersonalUuid"] = usuario,
    };

    /// <summary>Los primeros <paramref name="contestados"/> puntos, con Sí salvo el no cumplido.</summary>
    private static Dictionary<string, string> Respuestas(string folio, string noCumplido, int contestados)
    {
        var formulario = Puntos.Take(contestados).ToDictionary(
            punto => $"Verificacion.Respuestas[{punto}]", punto => punto == noCumplido ? "false" : "true");
        formulario["Verificacion.FolioCirugia"] = folio;
        return formulario;
    }
}
