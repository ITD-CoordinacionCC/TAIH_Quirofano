using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-03.1: si el guardado de la programación falla a mitad, la cirugía no queda y la solicitud sigue pendiente.</summary>
public class ProgramacionRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(ProgramacionPrueba.Rollback, "SALA-03", "2026-12-20T09:00:00")]
    public async Task Programar_FallaAMitad_HaceRollback(string folioSolicitud, string claveSala, string inicio)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var estado = await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioUrg, folioSolicitud);
        Assert.Equal(Solicitudes.Solicitada, estado.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, estado.GetProperty("cirugia").ValueKind);
    }
}
