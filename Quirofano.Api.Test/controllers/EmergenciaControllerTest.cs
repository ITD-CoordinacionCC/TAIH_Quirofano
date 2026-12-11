using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-21.2 a QX-21.5: la emergencia busca otra sala libre y, si no hay, retrasa las cirugías de menor prioridad.</summary>
public class EmergenciaControllerTest(QuirofanoApiSinSalasFactory factory) : IClassFixture<QuirofanoApiSinSalasFactory>
{
    /// <summary>
    /// QX-21.2: si la sala elegida está ocupada pero hay otra disponible y sin cirugías a esa hora,
    /// la emergencia entra en esa otra y no se retrasa nada, aunque la ocupante sea una cirugía en
    /// curso. Las salas libres pero fuera de servicio no cuentan.
    /// </summary>
    [Theory]
    [InlineData(SalasOcupadasPrueba.EmergenciaSobreElectiva, SalasOcupadasPrueba.SalaConElectiva, "2027-03-08T09:00:00", SalasOcupadasPrueba.SolicitudElectiva)]
    [InlineData(SalasOcupadasPrueba.EmergenciaSobreEnCurso, SalasOcupadasPrueba.SalaConEnCurso, "2027-03-09T09:00:00", SalasOcupadasPrueba.SolicitudEnCurso)]
    public async Task Emergencia_HayOtraSalaLibre_SeProgramaAhiSinRetrasar(string folio, string salaElegida, string inicio, string solicitudOcupante)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cirujano.PostAsync(Rutas.Programacion(folio), ApiCliente.CuerpoProgramacion(salaElegida, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        Assert.Equal(SalasOcupadasPrueba.SalaComodin, cirugia.GetProperty("claveSala").GetString());
        Assert.Equal(inicio, cirugia.GetProperty("inicioProgramado").GetString());
        Assert.Empty(cirugia.GetProperty("retrasadas").EnumerateArray());
        var ocupante = (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, solicitudOcupante)).GetProperty("cirugia");
        Assert.Equal(salaElegida, ocupante.GetProperty("claveSala").GetString());
        Assert.Equal(inicio, ocupante.GetProperty("inicioProgramado").GetString());
        Assert.Equal(JsonValueKind.Null, ocupante.GetProperty("ultimoMovimiento").ValueKind);
    }

    /// <summary>
    /// QX-21.2 a QX-21.4: sin ninguna sala libre, una emergencia recorre las cirugías de menor
    /// prioridad sin empalmes de sala ni de equipo, y cada una le muestra el retraso a su módulo de
    /// origen. Si la sala está libre a esa hora, no se recorre ninguna. Cada retraso va como
    /// "folio|solicitud|nuevoInicio|nuevoFin".
    /// </summary>
    [Theory]
    [InlineData(PrioridadPrueba.EmergenciaRetraso, PrioridadPrueba.SalaRetraso, "2027-03-01T09:00:00",
        PrioridadPrueba.Primera + "|" + PrioridadPrueba.SolicitudPrimera + "|2027-03-01T11:00:00|2027-03-01T12:00:00",
        PrioridadPrueba.Segunda + "|" + PrioridadPrueba.SolicitudSegunda + "|2027-03-01T12:00:00|2027-03-01T13:30:00")]
    [InlineData(PrioridadPrueba.EmergenciaConEmbarazo, PrioridadPrueba.SalaEmergencias, "2027-03-03T12:00:00",
        PrioridadPrueba.EmergenciaQueCede + "|QX-SOL-T-2135|2027-03-03T13:00:00|2027-03-03T14:00:00")]
    [InlineData(PrioridadPrueba.EmergenciaLibre, PrioridadPrueba.SalaEmergencias, "2027-03-03T16:00:00")]
    public async Task Emergencia_SalaOcupada_RetrasaLasDeMenorPrioridad(string folio, string sala, string inicio, params string[] retrasos)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cirujano.PostAsync(Rutas.Programacion(folio), ApiCliente.CuerpoProgramacion(sala, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        Assert.Equal(inicio, cirugia.GetProperty("inicioProgramado").GetString());
        var esperados = retrasos.Select(r => r.Split('|')).ToList();
        Assert.Equal(
            esperados.ConvertAll(r => $"{r[0]}|{r[2]}|{r[3]}"),
            cirugia.GetProperty("retrasadas").EnumerateArray()
                .Select(r => $"{r.GetProperty("folioCirugia").GetString()}|{r.GetProperty("inicioProgramado").GetString()}|{r.GetProperty("finProgramado").GetString()}")
                .ToList());
        foreach (var retraso in esperados)
        {
            var estado = (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, retraso[1])).GetProperty("cirugia");
            Assert.Equal(retraso[2], estado.GetProperty("inicioProgramado").GetString());
            Assert.Equal(retraso[3], estado.GetProperty("finProgramado").GetString());
            var movimiento = estado.GetProperty("ultimoMovimiento");
            Assert.Equal(MovimientosCirugia.Retraso, movimiento.GetProperty("tipo").GetString());
            Assert.Equal(MovimientosCirugia.MotivoRetraso, movimiento.GetProperty("motivo").GetString());
        }
    }

    /// <summary>
    /// QX-21.2 y QX-21.5: la cirugía que no se puede retrasar no se mueve, la que no estorba tampoco,
    /// y la emergencia no entra: en curso, o una emergencia de la misma prioridad.
    /// </summary>
    [Theory]
    [InlineData(PrioridadPrueba.EmergenciaEnCurso, PrioridadPrueba.SalaEnCurso, "2027-03-02T09:00:00", PrioridadPrueba.EnCurso, "QX-SOL-T-2122", "2027-03-02T08:30:00")]
    [InlineData(PrioridadPrueba.EmergenciaIgual, PrioridadPrueba.SalaEmergencias, "2027-03-03T09:00:00", PrioridadPrueba.EmergenciaProgramada, "QX-SOL-T-2134", "2027-03-03T09:00:00")]
    public async Task Emergencia_ConCirugiaQueNoSeRetrasa_409(
        string folio, string sala, string inicio, string folioCirugia, string solicitudCirugia, string inicioCirugia)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cirujano.PostAsync(Rutas.Programacion(folio), ApiCliente.CuerpoProgramacion(sala, inicio));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.SalaOcupada);
        Assert.Equal(Solicitudes.Solicitada, (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, folio)).GetProperty("estado").GetString());
        var otra = (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, solicitudCirugia)).GetProperty("cirugia");
        Assert.Equal(folioCirugia, otra.GetProperty("folioCirugia").GetString());
        Assert.Equal(inicioCirugia, otra.GetProperty("inicioProgramado").GetString());
        Assert.Equal(JsonValueKind.Null, otra.GetProperty("ultimoMovimiento").ValueKind);
    }
}
