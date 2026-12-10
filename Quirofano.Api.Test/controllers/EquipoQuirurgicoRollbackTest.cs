using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-05.1: si la asignación falla a mitad del guardado, la persona no queda en el equipo.</summary>
public class EquipoQuirurgicoRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(EquipoPrueba.Rollback, "0193a5b0-0000-7000-8000-0000000005c1")]
    public async Task AsignarIntegrante_FallaAMitad_HaceRollback(string folioCirugia, string persona)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Equipo(folioCirugia), ApiCliente.CuerpoIntegrante(persona, RolesEquipo.Cirujano));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.Empty(await ApiCliente.EquipoAsync(factory, folioCirugia));
    }
}
