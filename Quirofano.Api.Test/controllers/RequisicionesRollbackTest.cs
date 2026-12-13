using System.Net;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-18.1: si el guardado falla después de insertar el pedido y antes de sus artículos, no queda nada.</summary>
public class RequisicionesRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001851")]
    public async Task PedirReposicion_FallaAMitad_HaceRollback(string solicitante)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, RequisicionesControllerTest.Cuerpo(solicitante, "ALM-T-ROLLBACK:5"));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Empty(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
        Assert.DoesNotContain(ModulosFalsos.PeticionesAlmacen, cuerpo => cuerpo.Contains("ALM-T-ROLLBACK", StringComparison.Ordinal));
    }
}
