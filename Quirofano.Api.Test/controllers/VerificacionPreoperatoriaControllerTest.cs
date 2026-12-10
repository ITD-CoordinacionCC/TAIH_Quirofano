using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-06: verificación preoperatoria. Una prueba por caso de uso, por los controllers.</summary>
public class VerificacionPreoperatoriaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string HoraRegistro = "2026-12-10T02:00:00";

    /// <summary>QX-06.1: el jefe asigna como encargado a una cuenta de enfermería o de anestesiología; un nuevo encargado reemplaza al anterior.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.ParaAsignar, CuentasPrueba.VerificacionEnfermeria, CuentasPrueba.VerificacionAnestesia)]
    public async Task AsignarEncargado_QuedaElUltimo(string folioCirugia, string primero, string segundo)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);
        Assert.Equal(JsonValueKind.Null, (await ApiCliente.VerificacionAsync(factory, folioCirugia)).GetProperty("encargado").ValueKind);

        using var asignacion = await jefe.PutAsync(Rutas.Encargado(folioCirugia), ApiCliente.CuerpoEncargado(primero));
        using var reemplazo = await jefe.PutAsync(Rutas.Encargado(folioCirugia), ApiCliente.CuerpoEncargado(segundo));

        Assert.Equal(HttpStatusCode.OK, asignacion.StatusCode);
        Assert.Equal(primero, (await ApiCliente.AtributosAsync(asignacion, TiposRespuesta.EncargadoVerificacion)).GetProperty("encargado").GetString());
        var final = await ApiCliente.AtributosAsync(reemplazo, TiposRespuesta.EncargadoVerificacion);
        Assert.Equal(folioCirugia, final.GetProperty("folioCirugia").GetString());
        Assert.Equal(segundo, (await ApiCliente.VerificacionAsync(factory, folioCirugia)).GetProperty("encargado").GetString());
    }

    /// <summary>QX-06.1: el encargado debe ser una cuenta activa de enfermería o anestesiología, de una cirugía programada.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.EncargadoInvalido, CuentasPrueba.Cirujano, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, CuentasPrueba.Inactiva, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, CuentasPrueba.NoExiste, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, CuentasPrueba.ServicioCe, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, CuentasPrueba.ClientIdMuyLargo, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, "", HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EncargadoInvalido, null, HttpStatusCode.BadRequest, CodigosError.EncargadoInvalido)]
    [InlineData(VerificacionPrueba.EnCurso, CuentasPrueba.VerificacionAnestesia, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-2026-999999", CuentasPrueba.VerificacionAnestesia, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", CuentasPrueba.VerificacionAnestesia, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task AsignarEncargado_Invalido_SeRechaza(string folioCirugia, string? usuario, HttpStatusCode status, string codigoError)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await jefe.PutAsync(Rutas.Encargado(folioCirugia), ApiCliente.CuerpoEncargado(usuario));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        if (status != HttpStatusCode.NotFound)
        {
            var encargado = (await ApiCliente.VerificacionAsync(factory, folioCirugia)).GetProperty("encargado");
            Assert.NotEqual(CuentasPrueba.VerificacionAnestesia, encargado.ValueKind == JsonValueKind.String ? encargado.GetString() : null);
        }
    }

    /// <summary>
    /// QX-06.2 a QX-06.4: al abrir la verificación se consulta a Trabajo Social la identidad, a
    /// Expediente el resumen clínico y a Banco de Sangre la disponibilidad, con el grupo y el Rh del
    /// resumen; con la cirugía fuera de programada ya no se consulta.
    /// </summary>
    [Theory]
    [InlineData(VerificacionPrueba.SinCambios, VerificacionPrueba.EnCurso)]
    public async Task ConsultarVerificacion_TraeLoDeLosOtrosModulos(string programada, string enCurso)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.GetAsync(Rutas.Verificacion(programada));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var verificacion = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria);
        Assert.Equal(CuentasPrueba.VerificacionEnfermeria, verificacion.GetProperty("encargado").GetString());
        Assert.Equal(Verificacion.Puntos, verificacion.GetProperty("puntos").EnumerateArray().Select(p => p.GetString()!).ToList());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
        var antecedentes = verificacion.GetProperty("antecedentes");
        var identidad = antecedentes.GetProperty("identidad");
        Assert.Equal(Verificacion.Confirmado, identidad.GetProperty("estado").GetString());
        Assert.Equal(ModulosFalsos.NombrePaciente, identidad.GetProperty("paciente").GetProperty("nombreCompleto").GetString());
        Assert.Empty(identidad.GetProperty("paciente").GetProperty("consentimientos").EnumerateArray());
        var resumen = antecedentes.GetProperty("resumenClinico");
        Assert.Equal(Verificacion.Confirmado, resumen.GetProperty("estado").GetString());
        Assert.Equal("Penicilina", resumen.GetProperty("resumen").GetProperty("alergias")[0].GetProperty("sustancia").GetString());
        Assert.Equal("K35.8", resumen.GetProperty("resumen").GetProperty("diagnosticos")[0].GetProperty("codigoCie10").GetString());
        Assert.Empty(resumen.GetProperty("resumen").GetProperty("medicamentosActuales").EnumerateArray());
        var sangre = antecedentes.GetProperty("sangre");
        Assert.Equal(Verificacion.Confirmado, sangre.GetProperty("estado").GetString());
        Assert.Equal(6, sangre.GetProperty("disponibles").GetInt32());
        Assert.True(ModulosFalsos.ConsultasDisponibilidad.ContainsKey("componente=ERITROCITOS&grupo=O&rh=POSITIVO"));
        Assert.Equal(JsonValueKind.Null, (await ApiCliente.VerificacionAsync(factory, enCurso)).GetProperty("antecedentes").ValueKind);
    }

    /// <summary>QX-06.4: la sangre se consulta sin exigirla: sin pedido de sangre, con cero unidades o sin grupo del paciente, la cirugía es apta.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.SinSangre, Verificacion.NoRequerido, null, null)]
    [InlineData(VerificacionPrueba.SangreEnCero, Verificacion.Confirmado, 0, "componente=ERITROCITOS&grupo=B&rh=NEGATIVO")]
    [InlineData(VerificacionPrueba.SinGrupo, Verificacion.Confirmado, 6, "componente=PLASMA_FRESCO_CONGELADO")]
    public async Task RegistrarVerificacion_SangreNoSeExige(string folioCirugia, string estadoSangre, int? disponibles, string? consulta)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var verificacion = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria)).GetProperty("verificacion");
        Assert.Equal(Verificacion.Apta, verificacion.GetProperty("resultado").GetString());
        Assert.Equal(estadoSangre, verificacion.GetProperty("sangre").GetString());
        Assert.Equal(disponibles, verificacion.GetProperty("sangreDisponible").ValueKind == JsonValueKind.Null
            ? null
            : verificacion.GetProperty("sangreDisponible").GetInt32());
        if (consulta is not null)
        {
            Assert.True(ModulosFalsos.ConsultasDisponibilidad.ContainsKey(consulta));
        }
    }

    /// <summary>QX-06.5: con todos los puntos cumplidos la verificación es apta y la cirugía pasa a en preparación.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.Apta, CuentasPrueba.ServicioCe)]
    public async Task RegistrarVerificacion_TodoCumplido_EsApta(string folioCirugia, string cuentaOrigen)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var resultado = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria);
        var verificacion = resultado.GetProperty("verificacion");
        Assert.Equal(Verificacion.Apta, verificacion.GetProperty("resultado").GetString());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("motivo").ValueKind);
        Assert.Equal(EstadosCirugia.EnPreparacion, verificacion.GetProperty("estadoCirugia").GetString());
        Assert.Equal(Verificacion.Confirmado, verificacion.GetProperty("identidad").GetString());
        Assert.Equal(Verificacion.Confirmado, verificacion.GetProperty("resumenClinico").GetString());
        Assert.All(verificacion.GetProperty("puntos").EnumerateArray(), punto => Assert.True(punto.GetProperty("cumplido").GetBoolean()));
        Assert.Equal(CuentasPrueba.VerificacionEnfermeria, verificacion.GetProperty("responsable").GetString());
        Assert.Equal(HoraRegistro, verificacion.GetProperty("registradaEn").GetString());
        Assert.Equal(ModulosFalsos.NombrePaciente,
            resultado.GetProperty("antecedentes").GetProperty("identidad").GetProperty("paciente").GetProperty("nombreCompleto").GetString());
        var guardada = await ApiCliente.VerificacionAsync(factory, folioCirugia);
        Assert.Equal(EstadosCirugia.EnPreparacion, guardada.GetProperty("estadoCirugia").GetString());
        Assert.Equal(Verificacion.Apta, guardada.GetProperty("ultimaVerificacion").GetProperty("resultado").GetString());
        var cirugia = (await ApiCliente.EstadoSolicitudAsync(factory, cuentaOrigen, "QX-SOL-" + folioCirugia)).GetProperty("cirugia");
        Assert.Equal(EstadosCirugia.EnPreparacion, cirugia.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.Null, cirugia.GetProperty("ultimoMovimiento").ValueKind);
    }

    /// <summary>
    /// QX-06.6: con algún punto fallido, o un paciente que Trabajo Social o Expediente no conocen, la
    /// verificación es no apta y la cirugía se suspende con su motivo. El módulo de origen se entera
    /// por el ultimoMovimiento de su solicitud (REC-001).
    /// </summary>
    [Theory]
    [InlineData(VerificacionPrueba.PuntoFallido, "AYUNO_CUMPLIDO", "AYUNO_CUMPLIDO")]
    [InlineData(VerificacionPrueba.SinIdentidad, "", Verificacion.IdentidadConfirmada)]
    [InlineData(VerificacionPrueba.SinExpediente, "", Verificacion.ResumenClinicoDisponible)]
    [InlineData(VerificacionPrueba.CaidaConPuntoFallido, "SITIO_QUIRURGICO_MARCADO", "SITIO_QUIRURGICO_MARCADO")]
    public async Task RegistrarVerificacion_PuntoFallido_SuspendeLaCirugia(string folioCirugia, string noCumplidos, string puntoEnMotivo)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(noCumplidos));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var verificacion = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria)).GetProperty("verificacion");
        var motivo = $"Verificación preoperatoria no apta. Puntos no cumplidos: {puntoEnMotivo}.";
        Assert.Equal(Verificacion.NoApta, verificacion.GetProperty("resultado").GetString());
        Assert.Equal(motivo, verificacion.GetProperty("motivo").GetString());
        Assert.Equal(EstadosCirugia.Suspendida, verificacion.GetProperty("estadoCirugia").GetString());
        var cirugia = (await ApiCliente.EstadoSolicitudAsync(factory, CuentasPrueba.ServicioCe, "QX-SOL-" + folioCirugia)).GetProperty("cirugia");
        Assert.Equal(EstadosCirugia.Suspendida, cirugia.GetProperty("estado").GetString());
        var movimiento = cirugia.GetProperty("ultimoMovimiento");
        Assert.Equal(Verificacion.MovimientoSuspension, movimiento.GetProperty("tipo").GetString());
        Assert.Equal(motivo, movimiento.GetProperty("motivo").GetString());
        Assert.Equal(HoraRegistro, movimiento.GetProperty("fecha").GetString());
    }

    /// <summary>QX-06.7: si Trabajo Social, Expediente o Banco de Sangre no responden, se guarda como no verificada y la cirugía sigue programada.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.IdentidadCaida, Verificacion.TrabajoSocial)]
    [InlineData(VerificacionPrueba.ExpedienteCaido, Verificacion.Expediente)]
    [InlineData(VerificacionPrueba.DisponibilidadCaida, Verificacion.BancoSangre)]
    public async Task RegistrarVerificacion_ModuloSinRespuesta_NoVerificada(string folioCirugia, string modulo)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var verificacion = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria)).GetProperty("verificacion");
        Assert.Equal(Verificacion.NoVerificado, verificacion.GetProperty("resultado").GetString());
        Assert.Equal($"No se pudo verificar: no respondió {modulo}.", verificacion.GetProperty("motivo").GetString());
        var guardada = await ApiCliente.VerificacionAsync(factory, folioCirugia);
        Assert.Equal(EstadosCirugia.Programada, guardada.GetProperty("estadoCirugia").GetString());
        Assert.Equal(Verificacion.NoVerificado, guardada.GetProperty("ultimaVerificacion").GetProperty("resultado").GetString());
    }

    /// <summary>QX-06.8: no se verifica una cirugía que no está programada; tampoco una que no existe.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.EnCurso, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido, EstadosCirugia.EnCurso)]
    [InlineData(VerificacionPrueba.Suspendida, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido, EstadosCirugia.Suspendida)]
    [InlineData("QX-2026-999999", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, null)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, null)]
    public async Task RegistrarVerificacion_CirugiaNoProgramada_SeRechaza(
        string folioCirugia, HttpStatusCode status, string codigoError, string? estadoSinCambios)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));
        using var consulta = await encargada.GetAsync(Rutas.Verificacion(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        if (estadoSinCambios is null)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var verificacion = await ApiCliente.VerificacionAsync(factory, folioCirugia);
        Assert.Equal(estadoSinCambios, verificacion.GetProperty("estadoCirugia").GetString());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
    }

    /// <summary>QX-06.9: una verificación con puntos sin contestar, repetidos o que no existen no se guarda.</summary>
    [Theory]
    [InlineData("FALTA", "SITIO_QUIRURGICO_MARCADO")]
    [InlineData("NULO", "AYUNO_CUMPLIDO")]
    [InlineData("REPETIDO", "AYUNO_CUMPLIDO")]
    [InlineData("EXTRA", "PUNTO_INVENTADO")]
    [InlineData("SIN_LISTA", "CONSENTIMIENTO_QUIRURGICO_FIRMADO")]
    public async Task RegistrarVerificacion_PuntosSinContestar_SeRechaza(string caso, string punto)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);
        var folio = VerificacionPrueba.SinCambios;

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folio), ApiCliente.Json(CuerpoIncompleto(caso, punto)));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.PuntosSinContestar);
        Assert.Contains(punto, await respuesta.Content.ReadAsStringAsync());
        var verificacion = await ApiCliente.VerificacionAsync(factory, folio);
        Assert.Equal(EstadosCirugia.Programada, verificacion.GetProperty("estadoCirugia").GetString());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
    }

    /// <summary>Solo el encargado asignado registra la verificación; sin encargado, nadie.</summary>
    [Theory]
    [InlineData(VerificacionPrueba.SinCambios, CuentasPrueba.VerificacionAnestesia, HttpStatusCode.Forbidden, CodigosError.NoEsEncargado)]
    [InlineData(VerificacionPrueba.SinEncargado, CuentasPrueba.VerificacionEnfermeria, HttpStatusCode.Conflict, CodigosError.EncargadoNoAsignado)]
    public async Task RegistrarVerificacion_NoEsElEncargado_SeRechaza(string folioCirugia, string cuenta, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Equal(JsonValueKind.Null, (await ApiCliente.VerificacionAsync(factory, folioCirugia)).GetProperty("ultimaVerificacion").ValueKind);
    }

    /// <summary>
    /// Por rol (equipo.md, "Roles"): el jefe asigna y consulta pero no registra; enfermería y
    /// anestesiología no asignan; el cirujano y los módulos externos no entran.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano, true, true, true)]
    [InlineData(CuentasPrueba.ServicioCe, true, true, true)]
    [InlineData(CuentasPrueba.EquipoJefe, false, false, true)]
    [InlineData(CuentasPrueba.VerificacionAnestesia, false, true, false)]
    public async Task Verificacion_RolSinPermiso_403(string cuenta, bool consultaProhibida, bool asignacionProhibida, bool registroProhibido)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = VerificacionPrueba.SinEncargado;

        using var consulta = await cliente.GetAsync(Rutas.Verificacion(folio));
        // Al jefe sí se le permite asignar, pero a una cuenta que no puede ser encargada: nada cambia.
        using var asignacion = await cliente.PutAsync(Rutas.Encargado(folio), ApiCliente.CuerpoEncargado(CuentasPrueba.Cirujano));
        using var registro = await cliente.PostAsync(Rutas.Verificacion(folio), ApiCliente.CuerpoVerificacion(""));

        foreach (var (respuesta, prohibida) in new List<(HttpResponseMessage, bool)>
            { (consulta, consultaProhibida), (asignacion, asignacionProhibida), (registro, registroProhibido) })
        {
            if (prohibida)
            {
                await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
            }
        }

        var verificacion = await ApiCliente.VerificacionAsync(factory, folio);
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("encargado").ValueKind);
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
    }

    [Theory]
    [InlineData(VerificacionPrueba.SinCambios)]
    public async Task Verificacion_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Verificacion(folioCirugia));
        using var asignacion = await cliente.PutAsync(Rutas.Encargado(folioCirugia), ApiCliente.CuerpoEncargado(CuentasPrueba.VerificacionAnestesia));
        using var registro = await cliente.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        foreach (var respuesta in new List<HttpResponseMessage> { consulta, asignacion, registro })
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        }
    }

    /// <summary>Respuestas con un problema en el punto indicado; el resto, contestados como cumplidos.</summary>
    private static string CuerpoIncompleto(string caso, string punto)
    {
        var respuestas = Verificacion.Puntos.Where(p => caso != "FALTA" || p != punto)
            .Select(p => (object)new { punto = p, cumplido = caso == "NULO" && p == punto ? (bool?)null : true })
            .ToList();
        if (caso is "REPETIDO" or "EXTRA")
        {
            respuestas.Add(new { punto, cumplido = true });
        }

        var atributos = caso == "SIN_LISTA" ? (object)new { respuestas = (List<object>?)null } : new { respuestas };
        return JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.VerificacionPreoperatoria, attributes = atributos } });
    }
}
