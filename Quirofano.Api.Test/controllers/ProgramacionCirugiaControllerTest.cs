using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-04: reprogramar, suspender o cancelar una cirugía. Una prueba por caso de uso, por los controllers.</summary>
public class ProgramacionCirugiaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string HoraRegistro = "2026-12-10T02:00:00";

    /// <summary>
    /// QX-04.1: el jefe cambia la sala y el horario; la cirugía conserva su duración y el módulo de
    /// origen ve la reprogramación como ultimoMovimiento al consultar su solicitud (REC-001).
    /// </summary>
    [Theory]
    [InlineData(MovimientosPrueba.Reprogramar, MovimientosPrueba.OtraSala, "2026-12-21T10:00:00", "2026-12-21T11:00:00")]
    public async Task Reprogramar_OtraSalaYHorario_AvisaAlOrigen(string folio, string sala, string inicio, string finEsperado)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        using var origen = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioCe);

        using var respuesta = await jefe.PostAsync(
            Rutas.Reprogramacion(folio), ApiCliente.CuerpoProgramacion(new { claveSala = sala, inicioProgramado = inicio, motivo = "SALA_NO_DISPONIBLE" }));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramacionCirugia);
        Assert.Equal(sala, cirugia.GetProperty("claveSala").GetString());
        Assert.Equal(finEsperado, cirugia.GetProperty("finProgramado").GetString());
        using var consulta = await origen.GetAsync(Rutas.EstadoSolicitud(MovimientosPrueba.Solicitud(folio)));
        var enOrigen = (await ApiCliente.AtributosAsync(consulta, "solicitudCirugia")).GetProperty("cirugia");
        Assert.Equal(EstadosCirugia.Programada, enOrigen.GetProperty("estado").GetString());
        Assert.Equal(sala, enOrigen.GetProperty("claveSala").GetString());
        Assert.Equal(inicio, enOrigen.GetProperty("inicioProgramado").GetString());
        var movimiento = enOrigen.GetProperty("ultimoMovimiento");
        Assert.Equal(MovimientosCirugia.Reprogramacion, movimiento.GetProperty("tipo").GetString());
        Assert.Equal("SALA_NO_DISPONIBLE", movimiento.GetProperty("motivo").GetString());
        Assert.Equal(HoraRegistro, movimiento.GetProperty("fecha").GetString());
    }

    /// <summary>
    /// QX-04.1: no se reprograma encima de otra cirugía, a una sala que no existe, a un horario que
    /// ya pasó, sin motivo ni una cirugía que no está programada o no existe. Nada cambia.
    /// </summary>
    [Theory]
    [InlineData(MovimientosPrueba.Empalme, MovimientosPrueba.OtraSala, "2026-12-22T09:00:00", "EMERGENCIA", HttpStatusCode.Conflict, CodigosError.SalaOcupada)]
    [InlineData(MovimientosPrueba.SinCambios, "SALA-T99", "2026-12-28T09:00:00", "EMERGENCIA", HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada)]
    [InlineData(MovimientosPrueba.SinCambios, MovimientosPrueba.OtraSala, "2026-12-09T09:00:00", "EMERGENCIA", HttpStatusCode.BadRequest, CodigosError.InicioProgramadoInvalido)]
    [InlineData(MovimientosPrueba.SinCambios, MovimientosPrueba.OtraSala, "2026-12-28T09:00:00", null, HttpStatusCode.BadRequest, CodigosError.MotivoInvalido)]
    [InlineData(MovimientosPrueba.EnCurso, MovimientosPrueba.OtraSala, "2026-12-28T09:00:00", "EMERGENCIA", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-T-9999", MovimientosPrueba.OtraSala, "2026-12-28T09:00:00", "EMERGENCIA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", MovimientosPrueba.OtraSala, "2026-12-28T09:00:00", "EMERGENCIA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task Reprogramar_Invalida_NoCambiaNada(
        string folio, string sala, string inicio, string? motivo, HttpStatusCode status, string codigoError)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        var antes = await ProgramacionTextoAsync(jefe, folio);

        using var respuesta = await jefe.PostAsync(
            Rutas.Reprogramacion(folio), ApiCliente.CuerpoProgramacion(new { claveSala = sala, inicioProgramado = inicio, motivo }));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Equal(antes, await ProgramacionTextoAsync(jefe, folio));
    }

    /// <summary>
    /// QX-04.2: el jefe suspende con un motivo del catálogo; Banco de Sangre recibe la cancelación
    /// de la sangre pedida (ENV-007) y el módulo de origen ve la suspensión. Sin sangre pedida no se
    /// llama a Banco de Sangre; si ya la entregó completa, la suspensión sigue. Los pedidos urgentes
    /// (QX-11) se liberan igual, cada uno por su folio.
    /// </summary>
    [Theory]
    [InlineData(MovimientosPrueba.Suspender, "SOL-" + MovimientosPrueba.Suspender)]
    [InlineData(MovimientosPrueba.SuspenderSinSangre, null)]
    [InlineData(MovimientosPrueba.SangreEntregada, ModulosFalsos.FolioSangreEntregada)]
    public async Task Suspender_ConMotivo_LiberaLaSangre(string folio, string? folioSangre)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        using var origen = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioCe);

        using var respuesta = await jefe.PostAsync(Rutas.Suspension(folio), ApiCliente.CuerpoProgramacion(new { motivo = "PACIENTE_NO_APTO" }));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramacionCirugia);
        Assert.Equal(EstadosCirugia.Suspendida, cirugia.GetProperty("estado").GetString());
        AfirmarCancelacionSangre(folio, folioSangre, "PACIENTE_NO_APTO");
        using var consulta = await origen.GetAsync(Rutas.EstadoSolicitud(MovimientosPrueba.Solicitud(folio)));
        var enOrigen = await ApiCliente.AtributosAsync(consulta, "solicitudCirugia");
        Assert.Equal(EstadosCirugia.Suspendida, enOrigen.GetProperty("cirugia").GetProperty("estado").GetString());
        var movimiento = enOrigen.GetProperty("cirugia").GetProperty("ultimoMovimiento");
        Assert.Equal(MovimientosCirugia.Suspension, movimiento.GetProperty("tipo").GetString());
        Assert.Equal("PACIENTE_NO_APTO", movimiento.GetProperty("motivo").GetString());
    }

    /// <summary>
    /// QX-04.3: el jefe cancela con un motivo del catálogo; la solicitud queda CANCELADA para el
    /// módulo de origen y Banco de Sangre libera la sangre. Si estaba suspendida, Banco de Sangre ya
    /// la liberó y no se le vuelve a llamar.
    /// </summary>
    [Theory]
    [InlineData(MovimientosPrueba.Cancelar, "SOL-" + MovimientosPrueba.Cancelar)]
    [InlineData(MovimientosPrueba.CancelarSuspendida, null)]
    public async Task Cancelar_ConMotivo_CancelaLaSolicitud(string folio, string? folioSangre)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        using var origen = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioCe);

        using var respuesta = await jefe.PostAsync(Rutas.Cancelacion(folio), ApiCliente.CuerpoProgramacion(new { motivo = "SOLICITUD_DEL_PACIENTE" }));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramacionCirugia);
        Assert.Equal(EstadosCirugia.Cancelada, cirugia.GetProperty("estado").GetString());
        Assert.Equal("SOLICITUD_DEL_PACIENTE", (await ProgramacionAsync(jefe, folio)).GetProperty("motivoCancelacion").GetString());
        AfirmarCancelacionSangre(folio, folioSangre, "SOLICITUD_DEL_PACIENTE");
        using var consulta = await origen.GetAsync(Rutas.EstadoSolicitud(MovimientosPrueba.Solicitud(folio)));
        var enOrigen = await ApiCliente.AtributosAsync(consulta, "solicitudCirugia");
        Assert.Equal(Solicitudes.Cancelada, enOrigen.GetProperty("estado").GetString());
        Assert.Equal(EstadosCirugia.Cancelada, enOrigen.GetProperty("cirugia").GetProperty("estado").GetString());
    }

    /// <summary>
    /// QX-04.4: sin motivo o con uno que no existe se rechaza la suspensión y la cancelación;
    /// tampoco se suspende o cancela una cirugía en curso o que no existe. Si Banco de Sangre no
    /// confirma la liberación, responde 503. Nada cambia.
    /// </summary>
    [Theory]
    [InlineData("suspension", MovimientosPrueba.SinCambios, null, HttpStatusCode.BadRequest, CodigosError.MotivoInvalido)]
    [InlineData("suspension", MovimientosPrueba.SinCambios, "PORQUE_SI", HttpStatusCode.BadRequest, CodigosError.MotivoInvalido)]
    [InlineData("cancelacion", MovimientosPrueba.SinCambios, null, HttpStatusCode.BadRequest, CodigosError.MotivoInvalido)]
    [InlineData("cancelacion", MovimientosPrueba.SinCambios, "PORQUE_SI", HttpStatusCode.BadRequest, CodigosError.MotivoInvalido)]
    [InlineData("suspension", MovimientosPrueba.EnCurso, "EMERGENCIA", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("cancelacion", MovimientosPrueba.EnCurso, "EMERGENCIA", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("suspension", "QX-T-9999", "EMERGENCIA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("cancelacion", "QX-2026-999999-FOLIO-LARGO", "EMERGENCIA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("suspension", MovimientosPrueba.BancoCaido, "EMERGENCIA", HttpStatusCode.ServiceUnavailable, CodigosError.BancoSangreNoDisponible)]
    [InlineData("cancelacion", MovimientosPrueba.BancoCaido, "EMERGENCIA", HttpStatusCode.ServiceUnavailable, CodigosError.BancoSangreNoDisponible)]
    public async Task SuspenderOCancelar_Rechazado_NoCambiaNada(string accion, string folio, string? motivo, HttpStatusCode status, string codigoError)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ProgramacionJefe);
        var antes = await ProgramacionTextoAsync(jefe, folio);

        using var respuesta = await jefe.PostAsync($"{Rutas.Cirugias}/{folio}/{accion}", ApiCliente.CuerpoProgramacion(new { motivo }));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Equal(antes, await ProgramacionTextoAsync(jefe, folio));
    }

    /// <summary>Solo el jefe de quirófano reprograma, suspende o cancela (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Programacion_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = MovimientosPrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.ProgramacionCirugia(folio));
        using var reprogramacion = await cliente.PostAsync(Rutas.Reprogramacion(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));
        using var suspension = await cliente.PostAsync(Rutas.Suspension(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));
        using var cancelacion = await cliente.PostAsync(Rutas.Cancelacion(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));

        foreach (var respuesta in new List<HttpResponseMessage> { consulta, reprogramacion, suspension, cancelacion })
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        }
    }

    [Theory]
    [InlineData(MovimientosPrueba.SinCambios)]
    public async Task Programacion_SinToken_401(string folio)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.ProgramacionCirugia(folio));
        using var reprogramacion = await cliente.PostAsync(Rutas.Reprogramacion(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));
        using var suspension = await cliente.PostAsync(Rutas.Suspension(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));
        using var cancelacion = await cliente.PostAsync(Rutas.Cancelacion(folio), ApiCliente.CuerpoProgramacion(new { motivo = "EMERGENCIA" }));

        foreach (var respuesta in new List<HttpResponseMessage> { consulta, reprogramacion, suspension, cancelacion })
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        }
    }

    /// <summary>Banco de Sangre recibe una sola cancelación, con la clave de la cirugía como uidCancelacionOrigen.</summary>
    private static void AfirmarCancelacionSangre(string folio, string? folioSangre, string motivo)
    {
        if (folioSangre is null)
        {
            Assert.False(ModulosFalsos.CancelacionesSangre.ContainsKey(MovimientosPrueba.FolioSangre(folio)));
            return;
        }

        var cancelacion = Assert.Single(ModulosFalsos.CancelacionesSangre[folioSangre]);
        Assert.Equal(motivo, cancelacion.GetProperty("motivo").GetString());
        Assert.True(Guid.TryParse(cancelacion.GetProperty("uidCancelacionOrigen").GetString(), out _));
        if (folio is MovimientosPrueba.Suspender or MovimientosPrueba.Cancelar)
        {
            // El pedido urgente (QX-11) se libera por su folio, con su propio uidCancelacionOrigen.
            var adicional = Assert.Single(ModulosFalsos.CancelacionesSangre[MovimientosPrueba.FolioAdicional(folio)]);
            Assert.Equal(motivo, adicional.GetProperty("motivo").GetString());
            Assert.NotEqual(cancelacion.GetProperty("uidCancelacionOrigen").GetString(), adicional.GetProperty("uidCancelacionOrigen").GetString());
        }
    }

    /// <summary>La respuesta de la consulta como texto, para comparar antes y después; el error si no existe.</summary>
    private static async Task<string> ProgramacionTextoAsync(HttpClient cliente, string folio)
    {
        using var respuesta = await cliente.GetAsync(Rutas.ProgramacionCirugia(folio));
        return await respuesta.Content.ReadAsStringAsync();
    }

    private static async Task<JsonElement> ProgramacionAsync(HttpClient cliente, string folio)
    {
        using var respuesta = await cliente.GetAsync(Rutas.ProgramacionCirugia(folio));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramacionCirugia);
    }
}
