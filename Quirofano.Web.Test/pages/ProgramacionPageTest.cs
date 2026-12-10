using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-04 desde la página para reprogramar, suspender o cancelar.</summary>
public class ProgramacionPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-04.1: el jefe elige otra sala, otro inicio y el motivo; la página muestra el nuevo horario y el movimiento.</summary>
    [Theory]
    [InlineData(ProgramacionWebPrueba.Reprogramar)]
    public async Task Reprogramar_DesdeLaPagina_MuestraElNuevoHorario(string folio)
    {
        using var cliente = await ClienteConSesionAsync();
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.ProgramacionCirugiaDe(folio));
        Assert.Contains($"Sala {ProgramacionWebPrueba.Sala}, de 2026-12-20 08:00 a 2026-12-20 09:00.", antes);

        using var respuesta = await EnviarAsync(cliente, folio, "Reprogramar", new()
        {
            ["Reprogramacion.FolioCirugia"] = folio,
            ["Reprogramacion.ClaveSala"] = ProgramacionWebPrueba.OtraSala,
            ["Reprogramacion.InicioProgramado"] = "2026-12-21T10:00",
            ["Reprogramacion.Motivo"] = "SALA_NO_DISPONIBLE",
        });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains(
            $"La cirugía {folio} se reprogramó: queda PROGRAMADA en {ProgramacionWebPrueba.OtraSala}, de 2026-12-21 10:00 a 2026-12-21 11:00.", html);
        Assert.Contains("Último movimiento: REPROGRAMACION (SALA_NO_DISPONIBLE) el 2026-12-10 02:00.", html);
    }

    /// <summary>
    /// QX-04.2 y QX-04.3: el jefe suspende una cirugía programada y cancela una suspendida; la
    /// página muestra el estado nuevo, el movimiento y el motivo de la cancelación.
    /// </summary>
    [Theory]
    [InlineData(ProgramacionWebPrueba.Suspender, "Suspender", "Suspension", "se suspendió: queda SUSPENDIDA", "Último movimiento: SUSPENSION (PACIENTE_NO_APTO)")]
    [InlineData(ProgramacionWebPrueba.Cancelar, "Cancelar", "Cancelacion", "se canceló: queda CANCELADA", "Motivo de la cancelación: PACIENTE_NO_APTO")]
    public async Task SuspenderOCancelar_DesdeLaPagina_MuestraElEstado(string folio, string handler, string prefijo, string mensaje, string detalle)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await EnviarAsync(cliente, folio, handler, new()
        {
            [$"{prefijo}.FolioCirugia"] = folio,
            [$"{prefijo}.Motivo"] = "PACIENTE_NO_APTO",
        });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"La cirugía {folio} {mensaje}", html);
        Assert.Contains(detalle, html);
    }

    /// <summary>
    /// QX-04.4 y QX-04.1: sin motivo, a un horario que ya pasó o sin la cirugía, la página muestra
    /// el error y la cirugía sigue programada.
    /// </summary>
    [Theory]
    [InlineData("Suspender", "Suspension.Motivo", "", "El motivo es obligatorio")]
    [InlineData("Cancelar", "Cancelacion.Motivo", "PORQUE_SI", "El motivo es obligatorio")]
    [InlineData("Reprogramar", "Reprogramacion.InicioProgramado", "2026-12-09T10:00", "debe ser posterior a la hora actual")]
    [InlineData("Reprogramar", "Reprogramacion.FolioCirugia", "", "Falta la cirugía.")]
    [InlineData("Suspender", "Suspension.FolioCirugia", "", "Falta la cirugía.")]
    [InlineData("Cancelar", "Cancelacion.FolioCirugia", "", "Falta la cirugía.")]
    public async Task Cambio_Rechazado_MuestraElError(string handler, string campo, string valor, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = ProgramacionWebPrueba.SinCambios;
        var prefijo = campo[..campo.IndexOf('.')];
        var formulario = new Dictionary<string, string>
        {
            [$"{prefijo}.FolioCirugia"] = folio,
            [$"{prefijo}.Motivo"] = "EMERGENCIA",
            ["Reprogramacion.ClaveSala"] = ProgramacionWebPrueba.OtraSala,
            ["Reprogramacion.InicioProgramado"] = "2026-12-28T10:00",
        };
        formulario[campo] = valor;

        using var respuesta = await EnviarAsync(cliente, folio, handler, formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.Contains("PROGRAMADA</span>", await WebCliente.LeerPaginaAsync(cliente, Rutas.ProgramacionCirugiaDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error; en curso, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.ProgramacionCirugia, null)]
    [InlineData(Rutas.ProgramacionCirugia + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.ProgramacionCirugia + "?folio=" + ProgramacionWebPrueba.EnCurso, "En este estado la cirugía ya no se reprograma, suspende ni cancela.")]
    public async Task Buscar_SinFolioNoExisteOEnCurso(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Cancelar cirugía", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el jefe reprograma, suspende o cancela: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Programacion_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.ProgramacionCirugiaDe(ProgramacionWebPrueba.SinCambios));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.DoesNotContain("Cancelar cirugía", html);
    }

    /// <summary>Los formularios de la página exigen el token antifalsificación.</summary>
    [Theory]
    [InlineData("Suspender", "Suspension")]
    [InlineData("Cancelar", "Cancelacion")]
    [InlineData("Reprogramar", "Reprogramacion")]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string handler, string prefijo)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = ProgramacionWebPrueba.SinCambios;

        using var respuesta = await cliente.PostAsync(
            Rutas.CambioProgramacion(handler),
            new FormUrlEncodedContent(new Dictionary<string, string> { [$"{prefijo}.FolioCirugia"] = folio, [$"{prefijo}.Motivo"] = "EMERGENCIA" }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("PROGRAMADA</span>", await WebCliente.LeerPaginaAsync(cliente, Rutas.ProgramacionCirugiaDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(
        string usuario = CuentasWebPrueba.ProgramacionJefe, string secreto = CuentasWebPrueba.SecretoProgramacionJefe)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string folio, string handler, Dictionary<string, string> formulario) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.ProgramacionCirugiaDe(folio), Rutas.CambioProgramacion(handler), formulario);
}
