using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

public class EmergenciaRollbackTest(QuirofanoApiSinSalasFallaFactory factory) : IClassFixture<QuirofanoApiSinSalasFallaFactory>
{
    /// <summary>QX-21.2: si la emergencia falla a mitad, la cirugía que se había recorrido vuelve a su horario, sin el retraso.</summary>
    [Theory]
    [InlineData(PrioridadPrueba.EmergenciaRollback, PrioridadPrueba.SalaRollback, "2027-03-04T09:00:00", PrioridadPrueba.SolicitudRollback)]
    public async Task Emergencia_FallaAMitad_NoQuedaElRetraso(string folioSolicitud, string claveSala, string inicio, string solicitudRetrasada)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var emergencia = await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, folioSolicitud);
        Assert.Equal(Solicitudes.Solicitada, emergencia.GetProperty("estado").GetString());
        var retrasada = (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, solicitudRetrasada)).GetProperty("cirugia");
        Assert.Equal(inicio, retrasada.GetProperty("inicioProgramado").GetString());
        Assert.Equal(JsonValueKind.Null, retrasada.GetProperty("ultimoMovimiento").ValueKind);
    }
}
