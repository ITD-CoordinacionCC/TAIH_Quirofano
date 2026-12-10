using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-02.5 desde la página de solicitudes pendientes.</summary>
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

    /// <summary>El formulario de rechazo exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(SolicitudesWebPrueba.SinCambios)]
    public async Task Rechazar_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Rechazar, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Rechazo.FolioSolicitud"] = folio,
            ["Rechazo.Motivo"] = "Motivo de prueba",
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

    private static Task<HttpResponseMessage> RechazarAsync(HttpClient cliente, string folio, string motivo) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Solicitudes, Rutas.Rechazar, new Dictionary<string, string>
        {
            ["Rechazo.FolioSolicitud"] = folio,
            ["Rechazo.Motivo"] = motivo,
        });
}
