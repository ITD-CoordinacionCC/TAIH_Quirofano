using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-04: si el guardado falla a mitad, la cirugía y su solicitud quedan como estaban.</summary>
public class ProgramacionCirugiaRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData("reprogramacion", MovimientosPrueba.RollbackReprogramar)]
    [InlineData("suspension", MovimientosPrueba.RollbackSuspender)]
    [InlineData("cancelacion", MovimientosPrueba.RollbackCancelar)]
    public async Task Cambio_FallaAMitad_HaceRollback(string accion, string folio)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        using var antes = await jefe.GetAsync(Rutas.ProgramacionCirugia(folio));
        var atributos = new { claveSala = MovimientosPrueba.OtraSala, inicioProgramado = "2026-12-29T08:00:00", motivo = "EMERGENCIA" };

        using var respuesta = await jefe.PostAsync($"{Rutas.Cirugias}/{folio}/{accion}", ApiCliente.CuerpoProgramacion(atributos));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        using var despues = await jefe.GetAsync(Rutas.ProgramacionCirugia(folio));
        Assert.Equal(await antes.Content.ReadAsStringAsync(), await despues.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// Banco de Sangre se llama sin bloquear la cirugía; si mientras responde la cirugía empieza, la
    /// suspensión o la cancelación se rechazan con el estado nuevo.
    /// </summary>
    [Theory]
    [InlineData("suspension", MovimientosPrueba.CambiaAlSuspender)]
    [InlineData("cancelacion", MovimientosPrueba.CambiaAlCancelar)]
    public async Task SuspenderOCancelar_EmpiezaDuranteBancoSangre_SeRechaza(string accion, string folio)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);

        using var respuesta = await jefe.PostAsync($"{Rutas.Cirugias}/{folio}/{accion}", ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido);
        Assert.Contains(EstadosCirugia.EnCurso, await respuesta.Content.ReadAsStringAsync());
    }
}
