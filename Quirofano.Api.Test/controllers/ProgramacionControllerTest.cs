using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-03: programar cirugías. Una prueba por caso de uso, por los controllers.</summary>
public class ProgramacionControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-03.1: se asigna sala, fecha y hora, se genera el folio, la solicitud pasa a programada y
    /// el módulo de origen lo ve al consultar su solicitud.
    /// </summary>
    [Theory]
    [InlineData(ProgramacionPrueba.Programar, ProgramacionPrueba.PacienteProgramar, "SALA-01", "2026-12-14T09:00:00", "2026-12-14T10:30:00", CuentasPrueba.ServicioCe)]
    public async Task Programar_SolicitudPendiente_QuedaProgramada(
        string folioSolicitud, string paciente, string claveSala, string inicio, string fin, string cuentaOrigen)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        var folioCirugia = cirugia.GetProperty("folioCirugia").GetString()!;
        Assert.Matches(@"^QX-2026-\d{6}$", folioCirugia);
        Assert.Equal(folioSolicitud, cirugia.GetProperty("folioSolicitud").GetString());
        Assert.Equal(EstadosCirugia.Programada, cirugia.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, cirugia.GetProperty("folioBancoSangre").ValueKind);
        Assert.False(cirugia.TryGetProperty("id", out _));
        Assert.False(ModulosFalsos.PedidosSangre.ContainsKey(paciente));
        Assert.DoesNotContain(folioSolicitud, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
        var estado = await ApiCliente.EstadoSolicitudAsync(factory, cuentaOrigen, folioSolicitud);
        Assert.Equal(Solicitudes.Programada, estado.GetProperty("estado").GetString());
        var programada = estado.GetProperty("cirugia");
        Assert.Equal(folioCirugia, programada.GetProperty("folioCirugia").GetString());
        Assert.Equal(claveSala, programada.GetProperty("claveSala").GetString());
        Assert.Equal(inicio, programada.GetProperty("inicioProgramado").GetString());
        Assert.Equal(fin, programada.GetProperty("finProgramado").GetString());
        Assert.Equal(JsonValueKind.Null, programada.GetProperty("ultimoMovimiento").ValueKind);
    }

    /// <summary>QX-03.2: el fin sale de la duración estándar del procedimiento, la del catálogo que publica Quirófano.</summary>
    [Theory]
    [InlineData(ProgramacionPrueba.Duracion60, "PRC-004", 60, "SALA-04", "2026-12-16T08:00:00", "2026-12-16T09:00:00")]
    [InlineData(ProgramacionPrueba.Duracion120, "PRC-003", 120, "SALA-03", "2026-12-16T23:30:00", "2026-12-17T01:30:00")]
    public async Task Programar_CalculaElFinConLaDuracionEstandar(
        string folioSolicitud, string claveProcedimiento, int duracion, string claveSala, string inicio, string finEsperado)
    {
        using var origen = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioUrg);
        using var catalogo = await origen.GetAsync(Rutas.Procedimientos);
        var procedimientos = await ApiCliente.AtributosAsync(catalogo, TiposRespuesta.Procedimientos);
        var procedimiento = Assert.Single(
            procedimientos.EnumerateArray(), p => p.GetProperty("claveProcedimiento").GetString() == claveProcedimiento);
        Assert.Equal(duracion, procedimiento.GetProperty("duracionMinutos").GetInt32());
        Assert.Equal(duracion, (await ApiCliente.ConsultarPendientesAsync(factory))[folioSolicitud].GetProperty("duracionMinutos").GetInt32());
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        Assert.Equal(inicio, cirugia.GetProperty("inicioProgramado").GetString());
        Assert.Equal(finEsperado, cirugia.GetProperty("finProgramado").GetString());
        Assert.Equal(duracion, cirugia.GetProperty("duracionMinutos").GetInt32());
    }

    /// <summary>
    /// QX-03.3: no se programan dos cirugías en la misma sala al mismo tiempo. Una cirugía
    /// cancelada no ocupa la sala, y una que empieza cuando termina otra no se empalma.
    /// </summary>
    [Theory]
    [InlineData(ProgramacionPrueba.Traslape, "2026-12-15T09:30:00", HttpStatusCode.Conflict)]
    [InlineData(ProgramacionPrueba.Envolvente, "2026-12-15T08:00:00", HttpStatusCode.Conflict)]
    [InlineData(ProgramacionPrueba.SobreCancelada, "2026-12-15T12:00:00", HttpStatusCode.Created)]
    [InlineData(ProgramacionPrueba.Contigua, "2026-12-15T10:00:00", HttpStatusCode.Created)]
    public async Task Programar_SalaOcupada_NoSeEmpalma(string folioSolicitud, string inicio, HttpStatusCode esperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(
            Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(ProgramacionPrueba.SalaOcupada, inicio));

        Assert.Equal(esperado, respuesta.StatusCode);
        var pendiente = (await ApiCliente.ConsultarPendientesAsync(factory)).ContainsKey(folioSolicitud);
        Assert.Equal(esperado == HttpStatusCode.Conflict, pendiente);
        if (esperado == HttpStatusCode.Conflict)
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.SalaOcupada);
        }
    }

    /// <summary>QX-03.4: no se programa una solicitud que ya fue programada, rechazada o cancelada; tampoco una que no existe.</summary>
    [Theory]
    [InlineData(ProgramacionPrueba.FolioSolicitudProgramada, HttpStatusCode.Conflict, CodigosError.SolicitudNoPendiente, Solicitudes.Programada)]
    [InlineData(SolicitudesPrueba.FolioYaRechazada, HttpStatusCode.Conflict, CodigosError.SolicitudNoPendiente, Solicitudes.Rechazada)]
    [InlineData(ProgramacionPrueba.FolioCancelada, HttpStatusCode.Conflict, CodigosError.SolicitudNoPendiente, "CANCELADA")]
    [InlineData("QX-SOL-2026-999999", HttpStatusCode.NotFound, CodigosError.SolicitudNoEncontrada, null)]
    [InlineData("QX-SOL-2026-999999-LARGO", HttpStatusCode.NotFound, CodigosError.SolicitudNoEncontrada, null)]
    public async Task Programar_SolicitudNoPendiente_SeRechazaSinCambios(
        string folioSolicitud, HttpStatusCode status, string codigoError, string? estadoSinCambios)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(
            Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion("SALA-02", "2026-12-18T09:00:00"));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        using var origen = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.ServicioCe);
        using var consulta = await origen.GetAsync(Rutas.EstadoSolicitud(folioSolicitud));
        var estado = consulta.StatusCode == HttpStatusCode.OK
            ? (await ApiCliente.AtributosAsync(consulta, TiposRespuesta.SolicitudCirugia)).GetProperty("estado").GetString()
            : null;
        Assert.Equal(estadoSinCambios, estado);
    }

    /// <summary>
    /// QX-03.5: si la cirugía requiere sangre, se pide a Banco de Sangre con su componente, sus
    /// unidades y la prioridad del tipo de cirugía. La sangre de estabilización se muestra con la
    /// solicitud (REC-005).
    /// </summary>
    [Theory]
    [InlineData(ProgramacionPrueba.SangreUrgente, ProgramacionPrueba.PacienteSangreUrgente, "SALA-05", "2026-12-14T12:00:00", "PLAQUETAS", 2, "URGENTE", "BS-2026-000500")]
    [InlineData(ProgramacionPrueba.SangreElectiva, ProgramacionPrueba.PacienteSangreElectiva, "SALA-03", "2026-12-14T08:00:00", "ERITROCITOS", 1, "NORMAL", "")]
    public async Task Programar_RequiereSangre_LaPideABancoDeSangre(
        string folioSolicitud, string paciente, string claveSala, string inicio,
        string componente, int cantidad, string prioridad, string estabilizacion)
    {
        var pendiente = (await ApiCliente.ConsultarPendientesAsync(factory))[folioSolicitud];
        Assert.Equal(estabilizacion, string.Join(',', pendiente.GetProperty("sangreEstabilizacion").EnumerateArray()
            .Select(sangre => sangre.GetProperty("folioBancoSangre").GetString())));
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = ModulosFalsos.PedidosSangre[paciente];
        Assert.Equal(componente, pedido.GetProperty("componente").GetString());
        Assert.Equal(cantidad, pedido.GetProperty("cantidad").GetInt32());
        Assert.Equal(prioridad, pedido.GetProperty("prioridad").GetString());
        var uid = pedido.GetProperty("uidSolicitudOrigen").GetGuid();
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        Assert.Equal($"SOL-{uid}", cirugia.GetProperty("folioBancoSangre").GetString());
    }

    /// <summary>
    /// QX-03.6: se pide a Piso la cama de recuperación para cuando termine la cirugía. Si el
    /// paciente ya está hospitalizado (409), la cirugía se programa sin reserva.
    /// </summary>
    [Theory]
    [InlineData(ProgramacionPrueba.Cama, ProgramacionPrueba.PacienteCama, "SALA-02", "2026-12-14T16:00:00", "2026-12-14T17:30:00", true)]
    [InlineData(ProgramacionPrueba.Hospitalizado, ModulosFalsos.PacienteHospitalizado, "SALA-04", "2026-12-14T15:00:00", "2026-12-14T15:30:00", false)]
    public async Task Programar_PideLaCamaDeRecuperacionAPiso(
        string folioSolicitud, string paciente, string claveSala, string inicio, string fin, bool conReserva)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var cirugia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
        var folioCirugia = cirugia.GetProperty("folioCirugia").GetString();
        var pedido = ModulosFalsos.PedidosCama[paciente];
        Assert.Equal(folioCirugia, pedido.GetProperty("folioReferencia").GetString());
        Assert.Equal(fin, pedido.GetProperty("fechaIngresoEstimada").GetString());
        Assert.NotEqual(Guid.Empty, pedido.GetProperty("claveOrigen").GetGuid());
        Assert.Equal(conReserva ? $"PH-RC-{folioCirugia}" : null, cirugia.GetProperty("folioReservaCama").GetString());
        Assert.DoesNotContain(folioSolicitud, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>Si Banco de Sangre o Piso no responden, fallan o responden algo inválido: 503 y no queda nada programado.</summary>
    [Theory]
    [InlineData(ProgramacionPrueba.BancoCaido, "2026-12-19T08:00:00", CodigosError.BancoSangreNoDisponible)]
    [InlineData(ProgramacionPrueba.BancoSinConexion, "2026-12-19T09:00:00", CodigosError.BancoSangreNoDisponible)]
    [InlineData(ProgramacionPrueba.BancoTiempoAgotado, "2026-12-19T10:00:00", CodigosError.BancoSangreNoDisponible)]
    [InlineData(ProgramacionPrueba.BancoRespuestaInvalida, "2026-12-19T11:00:00", CodigosError.BancoSangreNoDisponible)]
    [InlineData(ProgramacionPrueba.PisoCaido, "2026-12-19T12:00:00", CodigosError.PisoNoDisponible)]
    [InlineData(ProgramacionPrueba.PisoSinFolio, "2026-12-19T13:00:00", CodigosError.PisoNoDisponible)]
    public async Task Programar_OtroModuloNoResponde_Responde503SinGuardar(string folioSolicitud, string inicio, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(Rutas.Programacion(folioSolicitud), ApiCliente.CuerpoProgramacion("SALA-01", inicio));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.ServiceUnavailable, codigoError);
        Assert.Contains(folioSolicitud, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>Sala o inicio faltantes o inválidos (en el pasado o con zona), o una sala que no existe: no se programa.</summary>
    [Theory]
    [InlineData(null, "2026-12-14T09:00:00", HttpStatusCode.BadRequest, CodigosError.ClaveSalaInvalida)]
    [InlineData("SALA-LARGA-99", "2026-12-14T09:00:00", HttpStatusCode.BadRequest, CodigosError.ClaveSalaInvalida)]
    [InlineData("SALA-01", null, HttpStatusCode.BadRequest, CodigosError.InicioProgramadoInvalido)]
    [InlineData("SALA-01", "2026-12-09T10:00:00", HttpStatusCode.BadRequest, CodigosError.InicioProgramadoInvalido)]
    [InlineData("SALA-01", "2026-12-14T09:00:00Z", HttpStatusCode.BadRequest, CodigosError.InicioProgramadoInvalido)]
    [InlineData("SALA-01", "2026-12-14T09:00:00-06:00", HttpStatusCode.BadRequest, CodigosError.InicioProgramadoInvalido)]
    [InlineData("SALA-01", "mañana", HttpStatusCode.BadRequest, CodigosError.SolicitudInvalida)]
    [InlineData("SALA-99", "2026-12-14T09:00:00", HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada)]
    public async Task Programar_DatosInvalidos_NoProgramaNada(string? claveSala, string? inicio, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(
            Rutas.Programacion(SolicitudesPrueba.FolioSinCambios), ApiCliente.CuerpoProgramacion(claveSala, inicio));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Contains(SolicitudesPrueba.FolioSinCambios, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>
    /// QX-03.1: cada módulo de origen consulta solo sus solicitudes; Piso ve las que mandó con PH o
    /// con HOS. Una solicitud de otro módulo responde 404, igual que una que no existe.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioPh, ProgramacionPrueba.FolioDeHos, HttpStatusCode.OK)]
    [InlineData(CuentasPrueba.ServicioUrg, ProgramacionPrueba.FolioCancelada, HttpStatusCode.NotFound)]
    [InlineData(CuentasPrueba.ServicioCe, "QX-SOL-2026-999999", HttpStatusCode.NotFound)]
    [InlineData(CuentasPrueba.ServicioCe, "QX-SOL-2026-999999-LARGO", HttpStatusCode.NotFound)]
    public async Task ConsultarSolicitud_ModuloDeOrigen_VeSoloLasSuyas(string cuenta, string folioSolicitud, HttpStatusCode status)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(Rutas.EstadoSolicitud(folioSolicitud));

        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(respuesta, status, CodigosError.SolicitudNoEncontrada);
            return;
        }

        var estado = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SolicitudCirugia);
        Assert.Equal(Solicitudes.Rechazada, estado.GetProperty("estado").GetString());
        Assert.Equal("Se atiende en piso.", estado.GetProperty("motivoRechazo").GetString());
        Assert.Equal(JsonValueKind.Null, estado.GetProperty("cirugia").ValueKind);
    }

    /// <summary>Solo el cirujano programa; solo los módulos de origen consultan solicitudes y procedimientos.</summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasJefe, "POST", "programacion")]
    [InlineData(CuentasPrueba.SalasEnfermeria, "POST", "programacion")]
    [InlineData(CuentasPrueba.ServicioCe, "POST", "programacion")]
    [InlineData(CuentasPrueba.Farmacia, "GET", Rutas.Procedimientos)]
    [InlineData(CuentasPrueba.Cirujano, "GET", Rutas.Procedimientos)]
    public async Task Programacion_SinPermiso_Responde403SinCambios(string cuenta, string metodo, string ruta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        using var peticion = new HttpRequestMessage(
            new HttpMethod(metodo), ruta == "programacion" ? Rutas.Programacion(SolicitudesPrueba.FolioSinCambios) : ruta)
        {
            Content = ApiCliente.CuerpoProgramacion("SALA-01", "2026-12-21T09:00:00"),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Contains(SolicitudesPrueba.FolioSinCambios, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>Ningún endpoint nuevo responde sin token.</summary>
    [Theory]
    [InlineData("POST", Rutas.SolicitudesInterna + "/" + SolicitudesPrueba.FolioSinCambios + "/programacion")]
    [InlineData("GET", Rutas.SolicitudesExterna + "/" + SolicitudesPrueba.FolioSinCambios)]
    [InlineData("GET", Rutas.Procedimientos)]
    public async Task Programacion_SinToken_Responde401(string metodo, string ruta)
    {
        using var cliente = factory.CreateClient();
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta)
        {
            Content = ApiCliente.CuerpoProgramacion("SALA-01", "2026-12-21T09:00:00"),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }
}
