using System.Net;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-02.1: si el guardado falla a mitad, no queda ni la solicitud ni su sangre de estabilización.</summary>
public class SolicitudesRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(CuentasPrueba.ServicioUrg, "URG",
        """sangreEstabilizacion=[{"folioBancoSangre":"BS-2026-000311","componente":"PLAQUETAS","solicitadas":2,"entregadas":2,"pendientes":0},{"folioBancoSangre":"BS-2026-000312","componente":"ERITROCITOS","solicitadas":1,"entregadas":0,"pendientes":1}]""")]
    public async Task RecibirSolicitud_FallaAMitad_HaceRollback(string cuenta, string moduloOrigen, string cambios)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var (cuerpo, paciente) = SolicitudesPrueba.Crear(moduloOrigen, "URG-2026-ROLLBACK", cambios);

        using var respuesta = await cliente.PostAsync(Rutas.SolicitudesExterna, cuerpo);

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);

        Assert.Equal(0, await ApiCliente.ContarPendientesAsync(factory, paciente));
    }
}
