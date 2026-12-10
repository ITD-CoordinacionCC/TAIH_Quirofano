using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-02: recibir solicitudes de cirugía. Una prueba por caso de uso, por los controllers.</summary>
public class SolicitudesCirugiaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string Sangre =
        """sangreEstabilizacion=[{"folioBancoSangre":"BS-2026-000310","componente":"CONCENTRADO_ERITROCITARIO","solicitadas":2,"entregadas":1,"pendientes":1}]""";

    /// <summary>
    /// QX-02.1: recibir una solicitud de Consulta Externa, Urgencias o Piso; queda SOLICITADA.
    /// Con claveOrigen, el reenvío responde 200 con la misma solicitud y no guarda otra (REC-005).
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "CE-2026-000881", "", null, null, false)]
    [InlineData(CuentasPrueba.ServicioUrg, "URG", "URG-2026-000017",
        "tipoCirugia=\"URGENTE\";medicoSolicitanteUuid=null;edadPaciente=null;pacienteEmbarazada=null;requiereSangre=true;componenteSangre=\"CONCENTRADO_ERITROCITARIO\";unidadesSangre=2;" + Sangre,
        "ERITROCITOS", 2, false)]
    [InlineData(CuentasPrueba.ServicioPh, "HOS", "PH-2026-000045",
        "claveOrigen=\"0193a5b0-0000-7000-8000-0000000000c1\";requiereSangre=true;componenteSangre=\"PLAQUETAS\";unidadesSangre=1;sangreEstabilizacion=[]",
        "PLAQUETAS", 1, true)]
    [InlineData(CuentasPrueba.PisoHos, "PH", "PH-2026-000046",
        "claveOrigen=\"0193a5b0-0000-7000-8000-0000000000c2\";tipoCirugia=\"EMERGENCIA\";sangreEstabilizacion=null", null, null, true)]
    public async Task RecibirSolicitud_DatosValidos_QuedaSolicitada(
        string cuenta, string moduloOrigen, string folioReferencia, string cambios,
        string? componenteEsperado, int? unidadesEsperadas, bool reenviar)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var (cuerpo, paciente) = SolicitudesPrueba.Crear(moduloOrigen, folioReferencia, cambios);

        using var respuesta = await cliente.PostAsync(Rutas.SolicitudesExterna, cuerpo);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SolicitudCirugia);
        var folio = atributos.GetProperty("folioSolicitud").GetString()!;
        Assert.Matches(@"^QX-SOL-2026-\d{6}$", folio);
        Assert.Equal(Solicitudes.Solicitada, atributos.GetProperty("estado").GetString());
        Assert.Equal(SolicitudesPrueba.FechaEsperada, atributos.GetProperty("fechaSolicitud").GetString());
        Assert.Empty(atributos.GetProperty("avisos").EnumerateArray());
        var guardada = (await ApiCliente.ConsultarPendientesAsync(factory))[folio];
        Assert.Equal(folioReferencia, guardada.GetProperty("folioReferencia").GetString());
        Assert.Equal(componenteEsperado, guardada.GetProperty("componenteSangre").GetString());
        Assert.Equal(unidadesEsperadas, guardada.GetProperty("unidadesSangre").ValueKind == JsonValueKind.Null ? null : guardada.GetProperty("unidadesSangre").GetInt32());
        if (reenviar)
        {
            var (otroCuerpo, _) = SolicitudesPrueba.Crear(moduloOrigen, folioReferencia, cambios + $";pacienteUuid=\"{paciente}\"");
            using var reenvio = await cliente.PostAsync(Rutas.SolicitudesExterna, otroCuerpo);
            Assert.Equal(HttpStatusCode.OK, reenvio.StatusCode);
            var repetida = await ApiCliente.AtributosAsync(reenvio, TiposRespuesta.SolicitudCirugia);
            Assert.Equal(folio, repetida.GetProperty("folioSolicitud").GetString());
            Assert.Equal(Solicitudes.Solicitada, repetida.GetProperty("estado").GetString());
        }

        Assert.Equal(1, await ApiCliente.ContarPendientesAsync(factory, paciente));
    }

    /// <summary>QX-02.2: si el paciente ya tiene otra solicitud activa, se acepta la nueva y avisos indica el empalme.</summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioUrg, "URG", "URG-2026-000090", SolicitudesPrueba.FolioActiva)]
    public async Task RecibirSolicitud_PacienteConOtraSolicitud_AvisaElEmpalme(
        string cuenta, string moduloOrigen, string folioReferencia, string folioEmpalme)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var (cuerpo, _) = SolicitudesPrueba.Crear(
            moduloOrigen, folioReferencia, $"pacienteUuid=\"{SolicitudesPrueba.PacienteConSolicitud}\"");

        using var respuesta = await cliente.PostAsync(Rutas.SolicitudesExterna, cuerpo);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SolicitudCirugia);
        var aviso = Assert.Single(atributos.GetProperty("avisos").EnumerateArray());
        Assert.Equal(folioEmpalme, aviso.GetProperty("folioSolicitud").GetString());
        Assert.Equal(Solicitudes.Solicitada, aviso.GetProperty("estado").GetString());
        Assert.Contains(folioEmpalme, aviso.GetProperty("detalle").GetString());
        Assert.Contains(atributos.GetProperty("folioSolicitud").GetString()!, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>QX-02.3: rechazar datos faltantes o un tipo u origen inválido, sin guardar nada.</summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "moduloOrigen", CodigosError.ModuloOrigenInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "moduloOrigen=\"LAB\"", CodigosError.ModuloOrigenInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "URG", "", CodigosError.ModuloOrigenInvalido)]
    [InlineData(CuentasPrueba.ServicioPh, "CE", "", CodigosError.ModuloOrigenInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "folioReferencia=\" \"", CodigosError.FolioReferenciaInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "folioReferencia=\"CE-2026-0000000000000000000000001\"", CodigosError.FolioReferenciaInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "pacienteUuid", CodigosError.PacienteRequerido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "claveProcedimiento=\"PRC-999\"", CodigosError.ProcedimientoInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "claveProcedimiento=\"PRC-0000000000001\"", CodigosError.ProcedimientoInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "diagnostico=\"\"", CodigosError.DiagnosticoInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "cie10=\"K80.1-K80.20\"", CodigosError.Cie10Invalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "tipoCirugia=\"urgente\"", CodigosError.TipoCirugiaInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "tipoCirugia", CodigosError.TipoCirugiaInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "edadPaciente=131", CodigosError.EdadPacienteInvalida)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "requiereSangre", CodigosError.RequiereSangreRequerido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "requiereSangre=true;componenteSangre=\"SANGRE_TOTAL\";unidadesSangre=2", CodigosError.ComponenteSangreInvalido)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "requiereSangre=true;componenteSangre=\"PLAQUETAS\";unidadesSangre=21", CodigosError.UnidadesSangreInvalidas)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", """sangreEstabilizacion=[{"folioBancoSangre":"BS-1","componente":"PLAQUETAS","solicitadas":0,"entregadas":0,"pendientes":0}]""", CodigosError.SangreEstabilizacionInvalida)]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "pacienteUuid=\"no-es-uuid\"", CodigosError.SolicitudInvalida)]
    public async Task RecibirSolicitud_DatosInvalidos_Responde400SinGuardar(
        string cuenta, string moduloOrigen, string cambios, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folioReferencia = $"INV-{Guid.NewGuid():N}"[..20];
        var (cuerpo, _) = SolicitudesPrueba.Crear(moduloOrigen, folioReferencia, cambios);

        using var respuesta = await cliente.PostAsync(Rutas.SolicitudesExterna, cuerpo);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, codigoError);
        Assert.DoesNotContain(
            (await ApiCliente.ConsultarPendientesAsync(factory)).Values,
            solicitud => solicitud.GetProperty("folioReferencia").GetString() == folioReferencia);
    }

    /// <summary>QX-02.4: rechazar una solicitud que requiere sangre pero no indica las unidades.</summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioUrg, "URG", "requiereSangre=true;componenteSangre=\"PLASMA_FRESCO_CONGELADO\";unidadesSangre=null")]
    [InlineData(CuentasPrueba.ServicioCe, "CE", "requiereSangre=true;componenteSangre=\"CONCENTRADO_PLAQUETARIO\";unidadesSangre")]
    public async Task RecibirSolicitud_SangreSinUnidades_Responde400SinGuardar(string cuenta, string moduloOrigen, string cambios)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var (cuerpo, paciente) = SolicitudesPrueba.Crear(moduloOrigen, "SANGRE-0001", cambios);

        using var respuesta = await cliente.PostAsync(Rutas.SolicitudesExterna, cuerpo);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.UnidadesSangreRequeridas);
        Assert.Equal(0, await ApiCliente.ContarPendientesAsync(factory, paciente));
    }

    /// <summary>QX-02.5: el jefe o el cirujano rechazan una solicitud con su motivo; queda RECHAZADA.</summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasJefe, SolicitudesPrueba.FolioParaRechazarJefe, "El paciente no cumple los criterios quirúrgicos.")]
    [InlineData(CuentasPrueba.Cirujano, SolicitudesPrueba.FolioParaRechazarCirujano, "  Se resuelve con tratamiento médico.  ")]
    public async Task RechazarSolicitud_ConMotivo_QuedaRechazada(string cuenta, string folio, string motivo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        Assert.Contains(folio, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);

        using var respuesta = await cliente.PostAsync(Rutas.Rechazo(folio), SolicitudesPrueba.Motivo(motivo));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SolicitudCirugia);
        Assert.Equal(folio, atributos.GetProperty("folioSolicitud").GetString());
        Assert.Equal(Solicitudes.Rechazada, atributos.GetProperty("estado").GetString());
        Assert.Equal(motivo.Trim(), atributos.GetProperty("motivoRechazo").GetString());
        Assert.Equal("PRC-001", atributos.GetProperty("claveProcedimiento").GetString());
        Assert.DoesNotContain(folio, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>QX-02.5: sin motivo, con un folio que no existe o con una solicitud que ya no está pendiente no se rechaza nada.</summary>
    [Theory]
    [InlineData(SolicitudesPrueba.FolioSinCambios, " ", HttpStatusCode.BadRequest, CodigosError.MotivoRechazoInvalido)]
    [InlineData("QX-SOL-2026-999999", "Motivo de prueba", HttpStatusCode.NotFound, CodigosError.SolicitudNoEncontrada)]
    [InlineData(SolicitudesPrueba.FolioSinCambios + "-LARGO-DE-MAS", "Motivo de prueba", HttpStatusCode.NotFound, CodigosError.SolicitudNoEncontrada)]
    [InlineData(SolicitudesPrueba.FolioYaRechazada, "Motivo de prueba", HttpStatusCode.Conflict, CodigosError.SolicitudNoPendiente)]
    public async Task RechazarSolicitud_NoProcede_RespondeErrorSinCambios(
        string folio, string motivo, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Rechazo(folio), SolicitudesPrueba.Motivo(motivo));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Contains(SolicitudesPrueba.FolioSinCambios, (await ApiCliente.ConsultarPendientesAsync(factory)).Keys);
    }

    /// <summary>
    /// Solo Consulta Externa, Urgencias y Piso mandan solicitudes, y solo el jefe y el cirujano las
    /// rechazan. Farmacia recibe el 403 en el formato anterior de errores (sección 4).
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Farmacia, "POST", Rutas.SolicitudesExterna, true)]
    [InlineData(CuentasPrueba.Cirujano, "POST", Rutas.SolicitudesExterna, false)]
    [InlineData(CuentasPrueba.SalasEnfermeria, "GET", Rutas.SolicitudesInterna, false)]
    [InlineData(CuentasPrueba.ServicioCe, "POST", Rutas.SolicitudesInterna + "/" + SolicitudesPrueba.FolioSinCambios + "/rechazo", false)]
    public async Task Solicitudes_SinPermiso_Responde403SinCambios(string cuenta, string metodo, string ruta, bool formatoAnterior)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var (cuerpo, paciente) = SolicitudesPrueba.Crear("CE", "PROHIBIDA-0001");
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta)
        {
            Content = ruta == Rutas.SolicitudesExterna ? cuerpo : SolicitudesPrueba.Motivo("Motivo de prueba"),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        if (formatoAnterior)
        {
            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            Assert.Equal(JsonValueKind.String, Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray()).ValueKind);
        }
        else
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        }

        var pendientes = await ApiCliente.ConsultarPendientesAsync(factory);
        Assert.Contains(SolicitudesPrueba.FolioSinCambios, pendientes.Keys);
        Assert.DoesNotContain(pendientes.Values, solicitud => solicitud.GetProperty("pacienteUuid").GetString() == paciente);
    }

    /// <summary>Ningún endpoint de los dos controllers responde sin token.</summary>
    [Theory]
    [InlineData("POST", Rutas.SolicitudesExterna)]
    [InlineData("GET", Rutas.SolicitudesInterna)]
    [InlineData("POST", Rutas.SolicitudesInterna + "/" + SolicitudesPrueba.FolioSinCambios + "/rechazo")]
    public async Task Solicitudes_SinToken_Responde401(string metodo, string ruta)
    {
        using var cliente = factory.CreateClient();
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta)
        {
            Content = SolicitudesPrueba.Motivo("Motivo de prueba"),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }
}
