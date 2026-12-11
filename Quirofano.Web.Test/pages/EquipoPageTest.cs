using System.Net;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-05 desde la página del equipo quirúrgico.</summary>
public class EquipoPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-05.1: el jefe asigna a una persona con su rol y la ve en el equipo con el nombre que dio Trabajo Social.</summary>
    [Theory]
    [InlineData(EquipoWebPrueba.ParaAsignar, "0193a5b0-0000-7000-8000-0000000005d1", "ANESTESIOLOGO")]
    public async Task Asignar_DesdeLaPagina_QuedaEnElEquipo(string folio, string persona, string rol)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.EquipoDe(folio));
        Assert.Contains("La cirugía todavía no tiene equipo asignado.", antes);
        Assert.Contains($"<option>{rol}</option>", antes);

        using var respuesta = await AsignarAsync(cliente, folio, persona, rol);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        var nombre = ModulosFalsos.NombrePersona(persona);
        Assert.Contains($"Se asignó a {nombre} como {rol} en la cirugía {folio}.", html);
        Assert.Contains($"<td>{rol}</td><td>{nombre}</td>", html);
        Assert.Contains($"href=\"/Cirugias/Verificacion?folio={folio}\">Siguiente paso: Verificación preoperatoria</a>", html);
    }

    /// <summary>QX-05.2 y validaciones: una persona que Trabajo Social no conoce, o un formulario incompleto, muestra el error.</summary>
    [Theory]
    [InlineData(ModulosFalsos.PersonalNoExiste, "CIRUJANO", "Trabajo Social no tiene registrada a la persona 00000000-0000-0000-0000-000000000404.")]
    [InlineData(ModulosFalsos.PersonalInactivo, "CIRUJANO", "no está activa en Trabajo Social.")]
    [InlineData("", "CIRUJANO", "La persona es obligatoria.")]
    [InlineData("0193a5b0-0000-7000-8000-0000000005d2", "ENFERMERA", "El rol debe ser CIRUJANO, AYUDANTE")]
    public async Task Asignar_Rechazado_MuestraElError(string persona, string rol, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        var folio = EquipoWebPrueba.SinCambios;

        using var respuesta = await AsignarAsync(cliente, folio, persona, rol);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.Contains("La cirugía todavía no tiene equipo asignado.", await WebCliente.LeerPaginaAsync(cliente, Rutas.EquipoDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error de la API.</summary>
    [Theory]
    [InlineData(Rutas.Equipo, null)]
    [InlineData(Rutas.Equipo + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    public async Task Buscar_SinFolioONoExiste(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("handler=Asignar", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el jefe asigna el equipo: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Equipo_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = EquipoWebPrueba.SinCambios;

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.EquipoDe(folio));
        using var respuesta = await AsignarAsync(cliente, folio, "0193a5b0-0000-7000-8000-0000000005d3", "CIRUJANO");

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>El formulario de asignación exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.Asignar, EquipoWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta, string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Integrante.FolioCirugia"] = folio,
            ["Integrante.PersonalUuid"] = "0193a5b0-0000-7000-8000-0000000005d4",
            ["Integrante.Rol"] = "CIRUJANO",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("La cirugía todavía no tiene equipo asignado.", await WebCliente.LeerPaginaAsync(cliente, Rutas.EquipoDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> AsignarAsync(HttpClient cliente, string folio, string persona, string rol) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.EquipoDe(folio), Rutas.Asignar, new Dictionary<string, string>
        {
            ["Integrante.FolioCirugia"] = folio,
            ["Integrante.PersonalUuid"] = persona,
            ["Integrante.Rol"] = rol,
        });
}
