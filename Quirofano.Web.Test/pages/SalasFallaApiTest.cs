using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>Si la API no responde o falla sin cuerpo de error, las páginas de salas y de solicitudes avisan sin romperse.</summary>
public class SalasFallaApiTest(QuirofanoWebFallaFactory factory) : IClassFixture<QuirofanoWebFallaFactory>
{
    private const string MensajeNoDisponible = "No se pudo completar la operación en este momento. Intenta más tarde.";

    [Theory]
    [InlineData(FallaApi.SinConexion, Rutas.Salas)]
    [InlineData(FallaApi.TiempoAgotado, Rutas.Salas)]
    [InlineData(FallaApi.Indisponible, Rutas.Salas)]
    [InlineData(FallaApi.Indisponible, Rutas.Solicitudes)]
    [InlineData(FallaApi.DemasiadasPeticiones, Rutas.Acceso + "?ClaveSala=SALA-W02&PersonalUuid=" + SalasWebPrueba.PersonalAsignado)]
    public async Task Pagina_ApiFalla_Avisa(FallaApi falla, string ruta)
    {
        factory.Handler.Falla = null;
        using var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        factory.Handler.Falla = falla;

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(MensajeNoDisponible, await WebCliente.LeerAsync(respuesta));
    }
}
