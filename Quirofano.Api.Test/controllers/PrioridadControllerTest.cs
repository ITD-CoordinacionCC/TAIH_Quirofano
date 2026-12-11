using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-21: prioridad de las cirugías con un árbol de decisión y retraso de las de menor prioridad ante una emergencia.</summary>
public class PrioridadControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-21.1: cada solicitud pendiente trae la prioridad y el criterio del árbol, y la lista va de
    /// la prioridad más alta a la más baja. Sin edad ni embarazo decide el tipo de cirugía (REC-005);
    /// una urgente con paciente embarazada va antes que una apendicitis urgente.
    /// </summary>
    [Theory]
    [InlineData(PrioridadPrueba.EmergenciaEmbarazada, 1, Prioridades.EmergenciaEmbarazada)]
    [InlineData(PrioridadPrueba.Emergencia, 2, Prioridades.Emergencia)]
    [InlineData(PrioridadPrueba.UrgenteEmbarazada, 3, Prioridades.UrgenteEmbarazada)]
    [InlineData(PrioridadPrueba.UrgenteMenor, 4, Prioridades.UrgenteVulnerable)]
    [InlineData(PrioridadPrueba.UrgenteMayor, 4, Prioridades.UrgenteVulnerable)]
    [InlineData(PrioridadPrueba.UrgenteSinDato, 5, Prioridades.Urgente)]
    [InlineData(PrioridadPrueba.ElectivaEmbarazada, 6, Prioridades.ElectivaEmbarazada)]
    [InlineData(PrioridadPrueba.ElectivaMayor, 7, Prioridades.ElectivaVulnerable)]
    [InlineData(PrioridadPrueba.Electiva, 8, Prioridades.Electiva)]
    public async Task Pendientes_PorPrioridad(string folio, int nivel, string criterio)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe);

        using var respuesta = await jefe.GetAsync(Rutas.SolicitudesInterna);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var pendientes = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SolicitudesCirugia)).EnumerateArray().ToList();
        var solicitud = Assert.Single(pendientes, s => s.GetProperty("folioSolicitud").GetString() == folio);
        Assert.Equal(nivel, solicitud.GetProperty("prioridad").GetInt32());
        Assert.Equal(criterio, solicitud.GetProperty("criterioPrioridad").GetString());
        var niveles = pendientes.ConvertAll(s => s.GetProperty("prioridad").GetInt32());
        Assert.Equal(niveles.Order().ToList(), niveles);
        var empatadas = pendientes.ConvertAll(s => s.GetProperty("folioSolicitud").GetString())
            .FindAll(f => f is PrioridadPrueba.UrgenteMenor or PrioridadPrueba.UrgenteMayor);
        Assert.Equal([PrioridadPrueba.UrgenteMenor, PrioridadPrueba.UrgenteMayor], empatadas);
    }
}
