using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-01.6 y QX-01.7 desde la página de acceso a sala.</summary>
public class AccesoSalaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-01.6: autoriza al personal asignado a la cirugía en curso en la sala.</summary>
    [Theory]
    [InlineData(SalasWebPrueba.ConCirugia, SalasWebPrueba.PersonalAsignado, SalasWebPrueba.Folio)]
    public async Task Acceso_PersonalAsignado_LoAutoriza(string claveSala, string personalUuid, string folio)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, $"{Rutas.Acceso}?ClaveSala={claveSala}&PersonalUuid={personalUuid}");

        Assert.Contains($"Acceso autorizado a la sala {claveSala}: está asignado a la cirugía {folio}.", html);
    }

    /// <summary>QX-01.7: niega el acceso a quien no está asignado; avisa si la sala o el dato no son válidos.</summary>
    [Theory]
    [InlineData(SalasWebPrueba.ConCirugia, SalasWebPrueba.PersonalSinAsignar, "Acceso negado a la sala SALA-W02: la persona no está asignada a la cirugía que se hace en ella.")]
    [InlineData("SALA-99", SalasWebPrueba.PersonalAsignado, "La sala SALA-99 no existe.")]
    [InlineData(SalasWebPrueba.ConCirugia, "no-es-un-uuid", "Escribe la clave de la sala y el identificador (UUID) de la persona.")]
    [InlineData("", SalasWebPrueba.PersonalAsignado, "Escribe la clave de la sala y el identificador (UUID) de la persona.")]
    public async Task Acceso_NoAutorizado_LoNiega(string claveSala, string personalUuid, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, $"{Rutas.Acceso}?ClaveSala={claveSala}&PersonalUuid={personalUuid}");

        Assert.Contains(mensajeEsperado, html);
        Assert.DoesNotContain("Acceso autorizado", html);
    }

    [Theory]
    [InlineData(Rutas.Acceso)]
    public async Task Acceso_SinDatos_SoloMuestraElFormulario(string ruta)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Verificar", html);
        Assert.DoesNotContain("alert", html);
    }

    private async Task<HttpClient> ClienteConSesionAsync()
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
