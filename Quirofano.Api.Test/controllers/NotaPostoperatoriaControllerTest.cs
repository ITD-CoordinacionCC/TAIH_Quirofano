using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-09: registrar la nota postoperatoria. Una prueba por caso de uso, por los controllers.</summary>
public class NotaPostoperatoriaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string HoraRegistro = "2026-12-10T02:00:00";

    /// <summary>
    /// QX-09.1: el cirujano registra procedimiento, hallazgos, sangrado, complicaciones y piezas a
    /// patología; las cuentas de gasas e instrumental salen del conteo. La nota llega a Expediente
    /// con el diagnóstico de la solicitud y se guarda el folio que da Expediente.
    /// </summary>
    [Theory]
    [InlineData(NotaPrueba.Terminada, true)]
    [InlineData(NotaPrueba.TerminadaSinPiezas, false)]
    public async Task Registrar_NotaCompleta_LlegaAExpediente(string folioCirugia, bool conPiezas)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        using var respuesta = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(Atributos(conPiezas)));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var nota = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.NotaPostoperatoria);
        var folioReferencia = folioCirugia + NotaPostoperatoria.SufijoFolio;
        Assert.Equal("EXP-DOC-" + folioReferencia, nota.GetProperty("folioDocumento").GetString());
        Assert.True(nota.GetProperty("cuentaGasasCorrecta").GetBoolean());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Nota), nota.GetProperty("responsable").GetString());
        Assert.Equal(HoraRegistro, nota.GetProperty("registradaEn").GetString());
        var documento = Assert.Single(ModulosFalsos.Documentos[folioReferencia]);
        Assert.Equal(NotaPostoperatoria.TipoDocumento, documento.GetProperty("tipoDocumento").GetString());
        Assert.Equal(NotaPrueba.CirujanoUuid, documento.GetProperty("autorPersonalUuid").GetString());
        Assert.Equal(HoraRegistro, documento.GetProperty("fechaHora").GetString());
        var contenido = documento.GetProperty("contenido");
        Assert.Equal("Apendicectomía", contenido.GetProperty("procedimientoRealizado").GetString());
        Assert.Equal(50, contenido.GetProperty("sangradoMl").GetInt32());
        Assert.True(contenido.GetProperty("cuentaInstrumentalCorrecta").GetBoolean());
        Assert.Equal(conPiezas ? ["Apéndice cecal"] : [],
            contenido.GetProperty("piezasPatologia").EnumerateArray().Select(p => p.GetString()).ToList());
        var diagnostico = Assert.Single(contenido.GetProperty("diagnosticos").EnumerateArray());
        Assert.Equal("K35.8", diagnostico.GetProperty("codigoCie10").GetString());
        Assert.Equal(NotaPrueba.Diagnostico, diagnostico.GetProperty("descripcion").GetString());
        Assert.Equal(NotaPostoperatoria.TipoDiagnostico, diagnostico.GetProperty("tipo").GetString());
        Assert.Equal(NotaPostoperatoria.CertezaDiagnostico, diagnostico.GetProperty("certeza").GetString());
        var guardada = (await NotaAsync(cirujano, folioCirugia)).GetProperty("nota");
        Assert.Equal("Apéndice inflamado sin perforación", guardada.GetProperty("hallazgos").GetString());
        Assert.Equal(conPiezas ? 1 : 0, guardada.GetProperty("piezasPatologia").GetArrayLength());
    }

    /// <summary>Al consultar se ven el estado, los cirujanos del equipo y las cuentas del conteo (null si no hay conteo).</summary>
    [Theory]
    [InlineData(NotaPrueba.SinCambios, true)]
    [InlineData(NotaPrueba.EnCurso, null)]
    public async Task ConsultarNota_MuestraCirujanosYCuentas(string folioCirugia, bool? cuentas)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        var consulta = await NotaAsync(cirujano, folioCirugia);

        var persona = Assert.Single(consulta.GetProperty("cirujanos").EnumerateArray());
        Assert.Equal(NotaPrueba.CirujanoUuid, persona.GetProperty("personalUuid").GetString());
        Assert.Equal(NotaPrueba.NombreCirujano, persona.GetProperty("nombreCompleto").GetString());
        Assert.False(string.IsNullOrEmpty(consulta.GetProperty("procedimientoProgramado").GetString()));
        Assert.Equal(cuentas, Booleano(consulta.GetProperty("cuentaGasasCorrecta")));
        Assert.Equal(cuentas, Booleano(consulta.GetProperty("cuentaInstrumentalCorrecta")));
        Assert.Equal(JsonValueKind.Null, consulta.GetProperty("nota").ValueKind);
    }

    /// <summary>
    /// QX-09.2: a la nota sin datos se le señala cada dato que le falta, uno por error, para que el
    /// cirujano la complete; los valores fuera de rango también se señalan. No se envía nada a
    /// Expediente ni se guarda nada.
    /// </summary>
    [Theory]
    [InlineData(NotaPrueba.SinCambios)]
    public async Task Registrar_NotaSinDatos_SenalaCadaFaltante(string folio)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        using var respuesta = await cirujano.PostAsync(Rutas.Nota(folio), ApiCliente.CuerpoNota(new { procedimientoRealizado = " " }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var errores = json.RootElement.GetProperty("errors").EnumerateArray().ToList();
        Assert.All(errores, error => Assert.Equal(CodigosError.NotaIncompleta, error.GetProperty("code").GetString()));
        Assert.Equal(
            [Mensajes.FaltaProcedimientoRealizado, Mensajes.FaltanHallazgos, Mensajes.FaltaSangrado, Mensajes.FaltanComplicaciones, Mensajes.FaltaCirujano],
            errores.Select(error => error.GetProperty("detail").GetString()).ToList());
        Assert.False(ModulosFalsos.Documentos.ContainsKey(folio + NotaPostoperatoria.SufijoFolio));
        Assert.Equal(JsonValueKind.Null, (await NotaAsync(cirujano, folio)).GetProperty("nota").ValueKind);
    }

    /// <summary>
    /// QX-09.2: un dato que falta o fuera de rango se señala; tampoco se registra si el cirujano no
    /// es del equipo, la cirugía no está terminada o no existe. No se envía nada a Expediente.
    /// </summary>
    [Theory]
    [InlineData(NotaPrueba.SinCambios, "SIN_HALLAZGOS", HttpStatusCode.BadRequest, CodigosError.NotaIncompleta, Mensajes.FaltanHallazgos)]
    [InlineData(NotaPrueba.SinCambios, "SIN_SANGRADO", HttpStatusCode.BadRequest, CodigosError.NotaIncompleta, Mensajes.FaltaSangrado)]
    [InlineData(NotaPrueba.SinCambios, "SANGRADO_NEGATIVO", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, Mensajes.SangradoInvalido)]
    [InlineData(NotaPrueba.SinCambios, "SANGRADO_ALTO", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, Mensajes.SangradoInvalido)]
    [InlineData(NotaPrueba.SinCambios, "HALLAZGOS_LARGOS", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, Mensajes.NotaTextoLargo)]
    [InlineData(NotaPrueba.SinCambios, "PIEZA_VACIA", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, Mensajes.PiezaInvalida)]
    [InlineData(NotaPrueba.SinCambios, "PIEZA_LARGA", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, Mensajes.PiezaInvalida)]
    [InlineData(NotaPrueba.SinCambios, "NO_ES_CIRUJANO", HttpStatusCode.BadRequest, CodigosError.NotaInvalida, "no es cirujano del equipo")]
    [InlineData(NotaPrueba.EnCurso, "COMPLETA", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido, "EN_CURSO")]
    [InlineData("QX-2026-999999", "COMPLETA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, "QX-2026-999999")]
    [InlineData("QX-2026-999999-FOLIO-LARGO", "COMPLETA", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, "QX-2026-999999")]
    public async Task Registrar_Invalida_SeRechaza(string folioCirugia, string caso, HttpStatusCode status, string codigoError, string mensaje)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        using var respuesta = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(AtributosDe(caso)));
        using var consulta = await cirujano.GetAsync(Rutas.Nota(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        Assert.False(ModulosFalsos.Documentos.ContainsKey(folioCirugia + NotaPostoperatoria.SufijoFolio));
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var nota = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.NotaPostoperatoria);
        Assert.Equal(JsonValueKind.Null, nota.GetProperty("nota").ValueKind);
    }

    /// <summary>
    /// QX-09.3: una segunda nota para la misma cirugía se rechaza. Expediente recibe el mismo
    /// folioReferencia y no crea otra; queda la primera.
    /// </summary>
    [Theory]
    [InlineData(NotaPrueba.DosVeces)]
    public async Task Registrar_DosVeces_LaSegundaSeRechaza(string folioCirugia)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        using var primera = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(Atributos(true)));
        using var segunda = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(Atributos(false)));

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        await ErroresEsperados.AfirmarAsync(segunda, HttpStatusCode.Conflict, CodigosError.NotaYaRegistrada);
        Assert.Equal(2, ModulosFalsos.Documentos[folioCirugia + NotaPostoperatoria.SufijoFolio].Count);
        var guardada = (await NotaAsync(cirujano, folioCirugia)).GetProperty("nota");
        Assert.Equal(1, guardada.GetProperty("piezasPatologia").GetArrayLength());
    }

    /// <summary>Si Expediente no recibe la nota, responde 503 y no se guarda nada.</summary>
    [Theory]
    [InlineData(NotaPrueba.ExpedienteCaido)]
    public async Task Registrar_ExpedienteNoResponde_NoSeGuarda(string folioCirugia)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);

        using var respuesta = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(Atributos(true)));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.ServiceUnavailable, CodigosError.ExpedienteNoDisponible);
        Assert.Single(ModulosFalsos.Documentos[folioCirugia + NotaPostoperatoria.SufijoFolio]);
        Assert.Equal(JsonValueKind.Null, (await NotaAsync(cirujano, folioCirugia)).GetProperty("nota").ValueKind);
    }

    /// <summary>Solo el cirujano registra la nota (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Anestesia)]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Nota_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = NotaPrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.Nota(folio));
        using var registro = await cliente.PostAsync(Rutas.Nota(folio), ApiCliente.CuerpoNota(Atributos(true)));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.False(ModulosFalsos.Documentos.ContainsKey(folio + NotaPostoperatoria.SufijoFolio));
    }

    [Theory]
    [InlineData(NotaPrueba.SinCambios)]
    public async Task Nota_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Nota(folioCirugia));
        using var registro = await cliente.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(Atributos(true)));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>Nota completa; sin piezas, la lista va en null.</summary>
    private static Dictionary<string, object?> Atributos(bool conPiezas) => new()
    {
        ["procedimientoRealizado"] = "Apendicectomía",
        ["hallazgos"] = "Apéndice inflamado sin perforación",
        ["sangradoMl"] = 50,
        ["complicaciones"] = "Ninguna",
        ["piezasPatologia"] = conPiezas ? new List<string> { "Apéndice cecal" } : null,
        ["cirujanoUuid"] = NotaPrueba.CirujanoUuid,
    };

    /// <summary>Una nota completa con un solo dato mal, según el caso.</summary>
    private static Dictionary<string, object?> AtributosDe(string caso)
    {
        var atributos = Atributos(true);
        var cambios = new Dictionary<string, (string Campo, object? Valor)>
        {
            ["SIN_HALLAZGOS"] = ("hallazgos", null),
            ["SIN_SANGRADO"] = ("sangradoMl", null),
            ["SANGRADO_NEGATIVO"] = ("sangradoMl", -1),
            ["SANGRADO_ALTO"] = ("sangradoMl", 20001),
            ["HALLAZGOS_LARGOS"] = ("hallazgos", new string('x', 1001)),
            ["PIEZA_VACIA"] = ("piezasPatologia", new List<string?> { "Apéndice cecal", " " }),
            ["PIEZA_LARGA"] = ("piezasPatologia", new List<string> { new('x', 201) }),
            ["NO_ES_CIRUJANO"] = ("cirujanoUuid", NotaPrueba.AnestesiologoUuid),
        };
        if (cambios.TryGetValue(caso, out var cambio))
        {
            atributos[cambio.Campo] = cambio.Valor;
        }

        return atributos;
    }

    private static bool? Booleano(JsonElement elemento) => elemento.ValueKind == JsonValueKind.Null ? null : elemento.GetBoolean();

    private static async Task<JsonElement> NotaAsync(HttpClient cliente, string folioCirugia)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Nota(folioCirugia));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.NotaPostoperatoria);
    }
}
