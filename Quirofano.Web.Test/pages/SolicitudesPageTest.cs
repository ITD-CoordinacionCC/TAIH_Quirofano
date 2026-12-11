using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-02.5 y QX-03 desde la página de solicitudes pendientes.</summary>
public class SolicitudesPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-02.5: el jefe rechaza una solicitud pendiente con su motivo y deja de verla en la lista.</summary>
    [Theory]
    [InlineData(SolicitudesWebPrueba.ParaRechazar, "El paciente se envía a otra unidad.")]
    public async Task RechazarSolicitud_ConMotivo_LaQuitaDePendientes(string folio, string motivo)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes);
        Assert.Contains(folio, antes);
        Assert.Contains("2 u. de PLAQUETAS", antes);
        Assert.DoesNotContain(SolicitudesWebPrueba.YaRechazada, antes);

        using var respuesta = await RechazarAsync(cliente, folio, motivo);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se rechazó la solicitud {folio}.", html);
        Assert.Contains("href=\"/Cirugias/Programa\">Siguiente paso: Programa del día</a>", html);
        Assert.DoesNotContain($"{folio} ·", html);
        Assert.Contains(SolicitudesWebPrueba.SinCambios, html);
    }

    /// <summary>QX-02.5: sin motivo, o con una solicitud que ya no está pendiente, la página muestra el error.</summary>
    [Theory]
    [InlineData(SolicitudesWebPrueba.SinCambios, "", "El motivo del rechazo es obligatorio.")]
    [InlineData(SolicitudesWebPrueba.YaRechazada, "Motivo de prueba", "La solicitud QX-SOL-2026-800003 ya no está pendiente: está RECHAZADA.")]
    public async Task RechazarSolicitud_NoProcede_MuestraElError(string folio, string motivo, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await RechazarAsync(cliente, folio, motivo);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.Contains(SolicitudesWebPrueba.SinCambios, await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes));
    }

    /// <summary>Un rol que no gestiona solicitudes no las ve: la página muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza)]
    public async Task Solicitudes_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes);

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.DoesNotContain(SolicitudesWebPrueba.SinCambios, html);
    }

    /// <summary>
    /// QX-03.1 y QX-03.2: el cirujano ve la duración estándar y la sangre de estabilización,
    /// programa la solicitud en una sala y deja de verla en pendientes.
    /// </summary>
    [Theory]
    [InlineData(SolicitudesWebPrueba.ParaProgramar, "SALA-01", "2026-12-14T09:00", "en SALA-01, de 2026-12-14 09:00 a 2026-12-14 10:00.")]
    public async Task Programar_DesdeLaPagina_LaQuitaDePendientes(string folio, string claveSala, string inicio, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes);
        Assert.Contains("60 min", antes);
        Assert.Contains("BS-2026-000777 · PLAQUETAS · 1 de 2 entregadas", antes);
        Assert.Contains($"<option value=\"{claveSala}\">", antes);

        using var respuesta = await ProgramarAsync(cliente, folio, claveSala, inicio);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains("Se programó la cirugía QX-2026-", html);
        Assert.Contains(mensajeEsperado, html);
        Assert.Contains("En el recorrido sigue Equipo quirúrgico, que hace: Jefe de quirófano.", html);
        Assert.Matches("href=\"/Cirugias/Imagen\\?folio=QX-2026-[0-9]{6}\">Siguiente paso: Estudios de imagen</a>", html);
        Assert.DoesNotContain($"{folio} ·", html);
    }

    /// <summary>
    /// QX-21.1 y QX-21.2: la solicitud muestra su prioridad del árbol; si la sala elegida para una
    /// emergencia está ocupada y hay otra libre, el mensaje dice que quedó en otra sala.
    /// </summary>
    [Theory]
    [InlineData(PrioridadWebPrueba.Emergencia, PrioridadWebPrueba.Sala, "2027-03-10T09:00",
        "Prioridad</dt>", "2 · Emergencia", "La sala " + PrioridadWebPrueba.Sala + " estaba ocupada y la emergencia quedó en una sala libre.")]
    public async Task Programar_EmergenciaConOtraSalaLibre_AvisaElCambioDeSala(
        string folio, string claveSala, string inicio, string etiqueta, string prioridad, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes);
        Assert.Contains(etiqueta, antes);
        Assert.Contains(prioridad, antes);

        using var respuesta = await ProgramarAsync(cliente, folio, claveSala, inicio);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains(mensajeEsperado, html);
        Assert.DoesNotContain("Se recorrieron por la emergencia", html);
        Assert.DoesNotContain($"{folio} ·", html);
    }

    /// <summary>QX-03: sin inicio, con un inicio en el pasado o con una sala que no existe, la página muestra el error.</summary>
    [Theory]
    [InlineData("SALA-01", "", "La fecha y hora de inicio son obligatorias.")]
    [InlineData("SALA-01", "2026-12-09T09:00", "inicioProgramado es obligatorio, en hora local sin zona, y debe ser posterior a la hora actual.")]
    [InlineData("SALA-99", "2026-12-14T12:00", "La sala SALA-99 no existe.")]
    public async Task Programar_Rechazado_MuestraElError(string claveSala, string inicio, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano);

        using var respuesta = await ProgramarAsync(cliente, SolicitudesWebPrueba.SinCambios, claveSala, inicio);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.Contains($"{SolicitudesWebPrueba.SinCambios} ·", await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes));
    }

    /// <summary>El jefe rechaza solicitudes pero no las programa: no ve el formulario y la API rechaza lo que envíe.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task Programar_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        Assert.DoesNotContain("handler=Programar", await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes));

        using var respuesta = await ProgramarAsync(cliente, SolicitudesWebPrueba.SinCambios, "SALA-01", "2026-12-14T13:00");

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
        Assert.Contains($"{SolicitudesWebPrueba.SinCambios} ·", await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes));
    }

    /// <summary>Los formularios de rechazo y de programación exigen el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.Rechazar, SolicitudesWebPrueba.SinCambios)]
    [InlineData(Rutas.Programar, SolicitudesWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta, string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano);

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Rechazo.FolioSolicitud"] = folio,
            ["Rechazo.Motivo"] = "Motivo de prueba",
            ["Programacion.FolioSolicitud"] = folio,
            ["Programacion.ClaveSala"] = "SALA-01",
            ["Programacion.InicioProgramado"] = "2026-12-14T14:00",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(folio, await WebCliente.LeerPaginaAsync(cliente, Rutas.Solicitudes));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> ProgramarAsync(HttpClient cliente, string folio, string claveSala, string inicio) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Solicitudes, Rutas.Programar, new Dictionary<string, string>
        {
            ["Programacion.FolioSolicitud"] = folio,
            ["Programacion.ClaveSala"] = claveSala,
            ["Programacion.InicioProgramado"] = inicio,
        });

    private static Task<HttpResponseMessage> RechazarAsync(HttpClient cliente, string folio, string motivo) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Solicitudes, Rutas.Rechazar, new Dictionary<string, string>
        {
            ["Rechazo.FolioSolicitud"] = folio,
            ["Rechazo.Motivo"] = motivo,
        });
}
