using System.Net;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-22.1: si el guardado falla después de insertar el pedido y antes de sus medicamentos, no queda nada.</summary>
public class MedicamentosRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(MedicamentosPrueba.Rollback, "010.000.0242.00|200 mg|INTRAVENOSA|2")]
    public async Task PedirMedicamentos_FallaAMitad_HaceRollback(string folioCirugia, string medicamento)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(
            Rutas.Medicamentos(folioCirugia), MedicamentosControllerTest.Cuerpo(MedicamentosPrueba.AnestesiologoUuid, medicamento));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Empty(await DespachosGuardados.ConsultarAsync(factory, folioCirugia));
    }
}
