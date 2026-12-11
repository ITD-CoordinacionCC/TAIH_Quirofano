using System.Net;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-14 desde la página de incidencias.</summary>
public class IncidenciasPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-14.1: la circulante registra una incidencia; Expediente la recibe y la página muestra su folio.</summary>
    [Theory]
    [InlineData(IncidenciasWebPrueba.ParaRegistrar, "FALLA_EQUIPO", "2026-12-10T01:30", "Falló el aspirador de la sala")]
    public async Task Registrar_ExpedienteLaRecibe_MuestraElFolio(string folio, string tipo, string fecha, string descripcion)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        Assert.Contains($"value=\"{folio}\"", await WebCliente.LeerPaginaAsync(cliente, Rutas.IncidenciasDe(folio)));

        using var respuesta = await EnviarAsync(cliente, folio, tipo, fecha, descripcion);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        var documento = Assert.Single(ModulosFalsos.Documentos[$"{folio}-INC-001"]);
        Assert.Equal(tipo, documento.GetProperty("contenido").GetProperty("tipoIncidencia").GetString());
        Assert.Contains($"Se registró la incidencia de la cirugía {folio}; folio en Expediente EXP-DOC-{folio}-INC-001.", html);
        Assert.Contains("En el recorrido sigue Nota postoperatoria, que hace: Cirujano.", html);
        Assert.Contains($"href=\"/Cirugias/Entrega?folio={folio}\">Siguiente paso: Entrega a recuperación</a>", html);
    }

    /// <summary>QX-14.2: sin descripción, con un tipo que no existe o sin folio, la página muestra el error y Expediente no recibe nada.</summary>
    [Theory]
    [InlineData(IncidenciasWebPrueba.SinCambios, "OTRA", "", "La descripción es obligatoria y no puede pasar de 500 caracteres.")]
    [InlineData(IncidenciasWebPrueba.SinCambios, "INCENDIO", "Algo pasó", "El tipo debe ser EVENTO_ADVERSO")]
    [InlineData("", "OTRA", "Algo pasó", "Falta el folio de la cirugía.")]
    public async Task Registrar_Invalida_MuestraElError(string folio, string tipo, string descripcion, string error)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        using var respuesta = await EnviarAsync(cliente, folio, tipo, "2026-12-10T01:30", descripcion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(error, await WebCliente.LeerAsync(respuesta));
        AfirmarSinDocumento();
    }

    /// <summary>
    /// Quien reporta se elige por nombre entre las personas del equipo con el rol de la sesión; si no
    /// hay ninguna, o no está en la lista, se escribe su UUID.
    /// </summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, "", IncidenciasWebPrueba.AutorUuid, "Circulante web")]
    [InlineData(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano, "", IncidenciasWebPrueba.CirujanoUuid, "Cirujano web de incidencias")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, "&escribir=true", null, null)]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, "", null, null)]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, "", null, null)]
    public async Task Formulario_QuienReporta_SeEligePorNombre(string usuario, string secreto, string extra, string? uuid, string? nombre)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.IncidenciasDe(IncidenciasWebPrueba.SinCambios) + extra);

        Assert.Equal(uuid is not null, html.Contains($"<option value=\"{uuid}\">{nombre}</option>", StringComparison.Ordinal));
        Assert.Equal(uuid is null, html.Contains("Escribe el UUID de quien reporta", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task Registrar_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        using var respuesta = await EnviarAsync(cliente, IncidenciasWebPrueba.SinCambios, "OTRA", "2026-12-10T01:30", "Algo pasó");

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
        AfirmarSinDocumento();
    }

    [Theory]
    [InlineData(IncidenciasWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        using var respuesta = await cliente.PostAsync(Rutas.Incidencias, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Incidencia.FolioCirugia"] = folio,
            ["Incidencia.AutorUuid"] = IncidenciasWebPrueba.AutorUuid,
            ["Incidencia.Tipo"] = "OTRA",
            ["Incidencia.FechaHora"] = "2026-12-10T01:30",
            ["Incidencia.Descripcion"] = "Algo pasó",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        AfirmarSinDocumento();
    }

    private static void AfirmarSinDocumento() => Assert.DoesNotContain(
        ModulosFalsos.Documentos.Keys,
        referencia => referencia.StartsWith($"{IncidenciasWebPrueba.SinCambios}-INC", StringComparison.Ordinal));

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string folio, string tipo, string fecha, string descripcion) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Incidencias, Rutas.Incidencias, new Dictionary<string, string>
        {
            ["Incidencia.FolioCirugia"] = folio,
            ["Incidencia.AutorUuid"] = IncidenciasWebPrueba.AutorUuid,
            ["Incidencia.Tipo"] = tipo,
            ["Incidencia.FechaHora"] = fecha,
            ["Incidencia.Descripcion"] = descripcion,
        });

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
