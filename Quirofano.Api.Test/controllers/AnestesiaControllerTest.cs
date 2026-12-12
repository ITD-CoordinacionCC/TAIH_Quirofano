using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-08: registrar el procedimiento anestésico. Una prueba por caso de uso, por los controllers.</summary>
public class AnestesiaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string HoraRegistro = "2026-12-10T02:00:00";
    private const string HoraInicio = "2026-12-10T00:05:00";
    private const string HoraFin = "2026-12-10T01:00:00";

    /// <summary>
    /// QX-08.1: el anestesiólogo registra tipo, ASA, tiempos, medicamentos y eventos; la nota
    /// anestésica llega a Expediente con su folio y se guarda el folio del documento. Sin
    /// medicamentos ni eventos, las listas van vacías.
    /// </summary>
    [Theory]
    [InlineData(AnestesiaPrueba.EnCurso, "GENERAL", 2, true)]
    [InlineData(AnestesiaPrueba.Terminada, "SEDACION", 6, false)]
    public async Task Registrar_DatosCompletos_LlegaAExpediente(string folioCirugia, string tipo, int asa, bool completo)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);

        using var respuesta = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(Atributos(tipo, asa, completo)));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var registro = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.RegistroAnestesico);
        var folioReferencia = folioCirugia + Anestesia.SufijoFolio;
        Assert.Equal("EXP-DOC-" + folioReferencia, registro.GetProperty("folioDocumento").GetString());
        Assert.Equal(asa, registro.GetProperty("clasificacionAsa").GetInt32());
        Assert.Equal(completo ? HoraFin : null, Texto(registro.GetProperty("horaFin")));
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Anestesia), registro.GetProperty("responsable").GetString());
        Assert.Equal(HoraRegistro, registro.GetProperty("registradaEn").GetString());
        var documento = Assert.Single(ModulosFalsos.Documentos[folioReferencia]);
        Assert.Equal(Anestesia.TipoDocumento, documento.GetProperty("tipoDocumento").GetString());
        Assert.Equal(AnestesiaPrueba.AnestesiologoUuid, documento.GetProperty("autorPersonalUuid").GetString());
        Assert.Equal(HoraRegistro, documento.GetProperty("fechaHora").GetString());
        var nota = documento.GetProperty("contenido");
        Assert.Equal(tipo, nota.GetProperty("tipoAnestesia").GetString());
        Assert.Equal(asa, nota.GetProperty("clasificacionAsa").GetInt32());
        Assert.Equal(HoraInicio, nota.GetProperty("horaInicio").GetString());
        Assert.Equal(completo ? 2 : 0, nota.GetProperty("medicamentos").GetArrayLength());
        Assert.Equal(completo ? ["2026-12-10T00:10:00", "2026-12-10T00:20:00"] : [],
            nota.GetProperty("eventos").EnumerateArray().Select(e => e.GetProperty("hora").GetString()).ToList());
        var guardado = (await AnestesiaAsync(anestesia, folioCirugia)).GetProperty("anestesia");
        Assert.Equal(tipo, guardado.GetProperty("tipoAnestesia").GetString());
        Assert.Equal(completo ? "Propofol" : null, guardado.GetProperty("medicamentos").EnumerateArray().Select(m => m.GetProperty("nombre").GetString()).FirstOrDefault());
        Assert.Equal(completo ? 2 : 0, guardado.GetProperty("eventos").GetArrayLength());
    }

    /// <summary>Al consultar se ven el estado y solo los anestesiólogos del equipo.</summary>
    [Theory]
    [InlineData(AnestesiaPrueba.SinCambios)]
    public async Task ConsultarAnestesia_MuestraLosAnestesiologos(string folioCirugia)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);

        var consulta = await AnestesiaAsync(anestesia, folioCirugia);

        Assert.Equal(EstadosCirugia.EnCurso, consulta.GetProperty("estadoCirugia").GetString());
        var persona = Assert.Single(consulta.GetProperty("anestesiologos").EnumerateArray());
        Assert.Equal(AnestesiaPrueba.AnestesiologoUuid, persona.GetProperty("personalUuid").GetString());
        Assert.Equal(AnestesiaPrueba.NombreAnestesiologo, persona.GetProperty("nombreCompleto").GetString());
        Assert.Equal(JsonValueKind.Null, consulta.GetProperty("anestesia").ValueKind);
    }

    /// <summary>
    /// QX-08.2: tipo que no existe, ASA fuera de 1 a 6, sin hora de inicio y demás datos
    /// incompletos se rechazan; tampoco se registra en una cirugía programada o que no existe. No
    /// se envía nada a Expediente ni se guarda nada.
    /// </summary>
    [Theory]
    [InlineData(AnestesiaPrueba.SinCambios, "TIPO_INEXISTENTE", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.TipoAnestesiaInvalido)]
    [InlineData(AnestesiaPrueba.SinCambios, "SIN_TIPO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.TipoAnestesiaInvalido)]
    [InlineData(AnestesiaPrueba.SinCambios, "ASA_0", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.AsaInvalida)]
    [InlineData(AnestesiaPrueba.SinCambios, "ASA_7", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.AsaInvalida)]
    [InlineData(AnestesiaPrueba.SinCambios, "SIN_ASA", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.AsaInvalida)]
    [InlineData(AnestesiaPrueba.SinCambios, "SIN_INICIO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.HoraInicioObligatoria)]
    [InlineData(AnestesiaPrueba.SinCambios, "FIN_ANTES", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.HoraFinInvalida)]
    [InlineData(AnestesiaPrueba.SinCambios, "SIN_ANESTESIOLOGO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.AnestesiologoObligatorio)]
    [InlineData(AnestesiaPrueba.SinCambios, "NO_ES_ANESTESIOLOGO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, "no es anestesiólogo del equipo")]
    [InlineData(AnestesiaPrueba.SinCambios, "MEDICAMENTO_SIN_VIA", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.MedicamentoInvalido)]
    [InlineData(AnestesiaPrueba.SinCambios, "MEDICAMENTO_NULO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.MedicamentoInvalido)]
    [InlineData(AnestesiaPrueba.SinCambios, "EVENTO_SIN_HORA", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.EventoInvalido)]
    [InlineData(AnestesiaPrueba.SinCambios, "EVENTO_LARGO", HttpStatusCode.BadRequest, CodigosError.AnestesiaInvalida, Mensajes.EventoInvalido)]
    [InlineData(AnestesiaPrueba.Programada, "COMPLETO", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido, "PROGRAMADA")]
    [InlineData("QX-2026-999999", "COMPLETO", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, "QX-2026-999999")]
    [InlineData("QX-2026-999999-FOLIO-LARGO", "COMPLETO", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, "QX-2026-999999")]
    public async Task Registrar_Invalido_SeRechaza(string folioCirugia, string caso, HttpStatusCode status, string codigoError, string mensaje)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);

        using var respuesta = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(AtributosDe(caso)));
        using var consulta = await anestesia.GetAsync(Rutas.Anestesia(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        Assert.False(ModulosFalsos.Documentos.ContainsKey(folioCirugia + Anestesia.SufijoFolio));
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var registro = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.RegistroAnestesico);
        Assert.Equal(JsonValueKind.Null, registro.GetProperty("anestesia").ValueKind);
    }

    /// <summary>
    /// QX-08.3: un segundo registro para la misma cirugía se rechaza. Expediente recibe el mismo
    /// folioReferencia y no crea otra nota; queda el primer registro.
    /// </summary>
    [Theory]
    [InlineData(AnestesiaPrueba.DosVeces)]
    public async Task Registrar_DosVeces_ElSegundoSeRechaza(string folioCirugia)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);

        using var primero = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(Atributos("REGIONAL", 3, true)));
        using var segundo = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(Atributos("LOCAL", 1, false)));

        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);
        await ErroresEsperados.AfirmarAsync(segundo, HttpStatusCode.Conflict, CodigosError.AnestesiaYaRegistrada);
        var folioReferencia = folioCirugia + Anestesia.SufijoFolio;
        Assert.Equal(2, ModulosFalsos.Documentos[folioReferencia].Count);
        var guardado = (await AnestesiaAsync(anestesia, folioCirugia)).GetProperty("anestesia");
        Assert.Equal("REGIONAL", guardado.GetProperty("tipoAnestesia").GetString());
        Assert.Equal(2, guardado.GetProperty("medicamentos").GetArrayLength());
    }

    /// <summary>Si Expediente no recibe la nota, responde 503 y no se guarda nada.</summary>
    [Theory]
    [InlineData(AnestesiaPrueba.ExpedienteCaido)]
    public async Task Registrar_ExpedienteNoResponde_NoSeGuarda(string folioCirugia)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);

        using var respuesta = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(Atributos("GENERAL", 2, true)));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.ServiceUnavailable, CodigosError.ExpedienteNoDisponible);
        Assert.Single(ModulosFalsos.Documentos[folioCirugia + Anestesia.SufijoFolio]);
        Assert.Equal(JsonValueKind.Null, (await AnestesiaAsync(anestesia, folioCirugia)).GetProperty("anestesia").ValueKind);
    }

    /// <summary>Solo el anestesiólogo registra la anestesia (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.EquipoJefe)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Anestesia_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = AnestesiaPrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.Anestesia(folio));
        using var registro = await cliente.PostAsync(Rutas.Anestesia(folio), ApiCliente.CuerpoAnestesia(Atributos("GENERAL", 2, true)));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.False(ModulosFalsos.Documentos.ContainsKey(folio + Anestesia.SufijoFolio));
    }

    [Theory]
    [InlineData(AnestesiaPrueba.SinCambios)]
    public async Task Anestesia_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Anestesia(folioCirugia));
        using var registro = await cliente.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(Atributos("GENERAL", 2, true)));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>Registro completo; sin "completo", sin hora de fin y con las listas en null.</summary>
    private static Dictionary<string, object?> Atributos(string tipo, int asa, bool completo) => new()
    {
        ["tipoAnestesia"] = tipo,
        ["clasificacionAsa"] = asa,
        ["horaInicio"] = HoraInicio,
        ["horaFin"] = completo ? HoraFin : null,
        ["anestesiologoUuid"] = AnestesiaPrueba.AnestesiologoUuid,
        ["medicamentos"] = completo
            ? new List<object> { new { nombre = "Propofol", dosis = "150 mg", via = "INTRAVENOSA" }, new { nombre = "Fentanilo", dosis = "100 mcg", via = "INTRAVENOSA" } }
            : null,
        ["eventos"] = completo
            ? new List<object>
            {
                new { hora = "2026-12-10T00:20:00", descripcion = "Hipotensión leve, se corrige con soluciones" },
                new { hora = "2026-12-10T00:10:00", descripcion = "Intubación sin complicaciones" },
            }
            : null,
    };

    /// <summary>Un registro completo con un solo dato mal, según el caso.</summary>
    private static Dictionary<string, object?> AtributosDe(string caso)
    {
        var atributos = Atributos("GENERAL", 2, true);
        var cambios = new Dictionary<string, (string Campo, object? Valor)>
        {
            ["TIPO_INEXISTENTE"] = ("tipoAnestesia", "TOTAL"),
            ["SIN_TIPO"] = ("tipoAnestesia", null),
            ["ASA_0"] = ("clasificacionAsa", 0),
            ["ASA_7"] = ("clasificacionAsa", 7),
            ["SIN_ASA"] = ("clasificacionAsa", null),
            ["SIN_INICIO"] = ("horaInicio", null),
            ["FIN_ANTES"] = ("horaFin", "2026-12-10T00:00:00"),
            ["SIN_ANESTESIOLOGO"] = ("anestesiologoUuid", null),
            ["NO_ES_ANESTESIOLOGO"] = ("anestesiologoUuid", AnestesiaPrueba.CirujanoUuid),
            ["MEDICAMENTO_SIN_VIA"] = ("medicamentos", new List<object> { new { nombre = "Propofol", dosis = "150 mg", via = " " } }),
            ["MEDICAMENTO_NULO"] = ("medicamentos", new List<object?> { null }),
            ["EVENTO_SIN_HORA"] = ("eventos", new List<object> { new { hora = (string?)null, descripcion = "Sin hora" } }),
            ["EVENTO_LARGO"] = ("eventos", new List<object> { new { hora = HoraInicio, descripcion = new string('x', 501) } }),
        };
        if (cambios.TryGetValue(caso, out var cambio))
        {
            atributos[cambio.Campo] = cambio.Valor;
        }

        return atributos;
    }

    private static string? Texto(JsonElement elemento) => elemento.ValueKind == JsonValueKind.Null ? null : elemento.GetString();

    private static async Task<JsonElement> AnestesiaAsync(HttpClient cliente, string folioCirugia)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Anestesia(folioCirugia));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.RegistroAnestesico);
    }
}
