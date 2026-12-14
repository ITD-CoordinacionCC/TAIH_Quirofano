using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-19: programa quirúrgico del día, para el personal y para Farmacia, Almacén y Trabajo Social.</summary>
public class ProgramaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string TodasDelDia = ProgramaDiaPrueba.Primera + "," + ProgramaDiaPrueba.Suspendida + ","
        + ProgramaDiaPrueba.Cancelada + "," + ProgramaDiaPrueba.Ultima;

    /// <summary>
    /// QX-19.1: el personal consulta las cirugías del día por sala y estado, por hora de inicio y
    /// sala; las suspendidas y canceladas aparecen con su estado. Sin fecha, las de hoy.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Circulante, ProgramaDiaPrueba.Fecha, null, null, TodasDelDia)]
    [InlineData(CuentasPrueba.Imagen, ProgramaDiaPrueba.Fecha, ProgramaDiaPrueba.SalaA, null, ProgramaDiaPrueba.Primera + "," + ProgramaDiaPrueba.Cancelada)]
    [InlineData(CuentasPrueba.Sangre, ProgramaDiaPrueba.Fecha, null, EstadosCirugia.Programada, ProgramaDiaPrueba.Primera + "," + ProgramaDiaPrueba.Ultima)]
    [InlineData(CuentasPrueba.ProgramacionJefe, ProgramaDiaPrueba.Fecha, ProgramaDiaPrueba.SalaB, EstadosCirugia.Suspendida, ProgramaDiaPrueba.Suspendida)]
    [InlineData(CuentasPrueba.Circulante, ProgramaDiaPrueba.Fecha, "SALA-T99", null, "")]
    [InlineData(CuentasPrueba.Circulante, "2027-01-05", null, null, "")]
    public async Task ConsultarPrograma_DelDia_PorSalaYEstado(string cuenta, string fecha, string? claveSala, string? estado, string folios)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(RutaInterna(fecha, claveSala, estado));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var programa = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramaQuirurgico);
        Assert.Equal(fecha, programa.GetProperty("fecha").GetString());
        Assert.Equal(claveSala, programa.GetProperty("claveSala").GetString());
        Assert.Equal(estado, programa.GetProperty("estado").GetString());
        var cirugias = programa.GetProperty("cirugias").EnumerateArray().ToList();
        Assert.Equal(folios, string.Join(',', cirugias.Select(c => c.GetProperty("folioCirugia").GetString())));
        if (cirugias.FirstOrDefault(c => c.GetProperty("folioCirugia").GetString() == ProgramaDiaPrueba.Ultima) is { ValueKind: JsonValueKind.Object } ultima)
        {
            Assert.Equal(ProgramaDiaPrueba.SalaB, ultima.GetProperty("claveSala").GetString());
            Assert.Equal("URGENTE", ultima.GetProperty("tipoCirugia").GetString());
            Assert.Equal("2026-12-31T12:00:00", ultima.GetProperty("inicioProgramado").GetString());
            Assert.Equal("2026-12-31T13:00:00", ultima.GetProperty("finProgramado").GetString());
            Assert.Equal("0193a5b0-0000-7000-8000-000000001904", ultima.GetProperty("pacienteUuid").GetString());
            Assert.False(string.IsNullOrEmpty(ultima.GetProperty("procedimiento").GetString()));
        }
    }

    /// <summary>
    /// QX-19: todo el personal abre la ficha de una cirugía por su folio, en cualquier estado, con su
    /// avance y los folios que ya existan, sin contenido clínico; el motivo va como código. avance:
    /// roles|encargado|verificación|fases|conteo,anestesia,nota,entrega. folios:
    /// reserva|ingreso|sangre|despachos|estudios|nota|anestesia|incidencias, estos tres de Expediente.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasLimpieza, ProgramaDiaPrueba.Primera, EstadosCirugia.Programada, null,
        "|||| ", "|||||||")]
    [InlineData(CuentasPrueba.Apoyo, ProgramaDiaPrueba.Suspendida, EstadosCirugia.Suspendida, "FALTA_DE_PERSONAL",
        "|||| ", "|||||||")]
    [InlineData(CuentasPrueba.SalasLimpieza, ProgramaDiaPrueba.SuspendidaNoApta, EstadosCirugia.Suspendida,
        MovimientosCirugia.MotivoVerificacionNoApta, "||NO_APTA|| ", "|||||||")]
    [InlineData(CuentasPrueba.ProgramacionJefe, ProgramaDiaPrueba.Cancelada, EstadosCirugia.Cancelada, "DECISION_MEDICA",
        "|||| ", "|||||||")]
    [InlineData(CuentasPrueba.Cirujano, ProgramaDiaPrueba.EnPreparacion, EstadosCirugia.EnPreparacion, null,
        "ANESTESIOLOGO,CIRCULANTE,CIRUJANO|enfermera-ficha|APTA|ENTRADA| ",
        "PH-RES-QX-T-1907||BS-QX-T-1907|||||")]
    [InlineData(CuentasPrueba.Anestesia, ProgramaDiaPrueba.EnCurso, EstadosCirugia.EnCurso, null,
        "ANESTESIOLOGO,CIRCULANTE,CIRUJANO|enfermera-ficha|APTA|ENTRADA,PAUSA_QUIRURGICA|anestesia",
        "PH-RES-QX-T-1908||BS-QX-T-1908,BS-ESTABLE-1908,BS-URGENTE-1908|FAR-DES-1908|IMG-1908||EC-ANE-1908|EC-INC-1908")]
    [InlineData(CuentasPrueba.Circulante, ProgramaDiaPrueba.Terminada, EstadosCirugia.Terminada, null,
        "ANESTESIOLOGO,CIRCULANTE,CIRUJANO|enfermera-ficha|APTA|ENTRADA,PAUSA_QUIRURGICA,SALIDA|conteo,anestesia,nota,entrega",
        "PH-RES-QX-T-1909|PH-ING-1909|BS-QX-T-1909|||EC-NOTA-1909|EC-ANE-1909|")]
    public async Task ConsultarFicha_PorFolio_AvanceYFolios(
        string cuenta, string folio, string estado, string? motivo, string avance, string folios)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(Rutas.Ficha(folio));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain(ProgramaDiaPrueba.Clinico, cuerpo);
        Assert.DoesNotContain("Puntos no cumplidos", cuerpo);
        Assert.All(Verificacion.Puntos, punto => Assert.DoesNotContain(punto, cuerpo));
        var ficha = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.FichaCirugia);
        Assert.Equal(folio, ficha.GetProperty("folioCirugia").GetString());
        Assert.Equal(estado, ficha.GetProperty("estado").GetString());
        Assert.Equal(motivo, ficha.GetProperty("motivo").GetString());
        Assert.StartsWith("0193a5b0", ficha.GetProperty("pacienteUuid").GetString());
        Assert.StartsWith("SALA-T", ficha.GetProperty("claveSala").GetString());
        Assert.Equal(avance.TrimEnd(), Resumir(ficha.GetProperty("avance")));
        var externos = ficha.GetProperty("folios");
        Assert.Equal($"QX-SOL-{folio}", externos.GetProperty("folioSolicitud").GetString());
        Assert.Equal($"REF-{folio}", externos.GetProperty("folioReferencia").GetString());
        Assert.Equal(folios, string.Join('|', new[] { "folioReservaCama", "folioIngreso", "sangre", "despachos", "estudiosImagen",
                "documentoNotaPostoperatoria", "documentoNotaAnestesica", "documentosIncidencias" }
            .Select(campo => Texto(externos.GetProperty(campo)))));
    }

    /// <summary>QX-19 y QX-C.1: un folio que no existe, o más largo que la columna, responde 404.</summary>
    [Theory]
    [InlineData("QX-2026-999999")]
    [InlineData("QX-2026-99999999999999999999")]
    public async Task ConsultarFicha_FolioInexistente_404(string folio)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.GetAsync(Rutas.Ficha(folio));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
    }

    /// <summary>QX-19.1: sin fecha se consulta el día de hoy (2026-12-10 en el reloj de las pruebas).</summary>
    [Theory]
    [InlineData("2026-12-10")]
    public async Task ConsultarPrograma_SinFecha_EsHoy(string hoy)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.GetAsync(Rutas.Programa);

        var programa = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ProgramaQuirurgico);
        Assert.Equal(hoy, programa.GetProperty("fecha").GetString());
        Assert.All(programa.GetProperty("cirugias").EnumerateArray(), c => Assert.StartsWith(hoy, c.GetProperty("inicioProgramado").GetString()));
    }

    /// <summary>QX-19.1: una fecha, una sala o un estado que no son válidos se rechazan.</summary>
    [Theory]
    [InlineData("20-12-2026", null, null, CodigosError.FechaInvalida)]
    [InlineData("2026-02-30", null, null, CodigosError.FechaInvalida)]
    [InlineData(ProgramaDiaPrueba.Fecha, "SALA-DEMASIADO-LARGA", null, CodigosError.FiltroProgramaInvalido)]
    [InlineData(ProgramaDiaPrueba.Fecha, null, "ABIERTA", CodigosError.FiltroProgramaInvalido)]
    public async Task ConsultarPrograma_FiltroInvalido_400(string fecha, string? claveSala, string? estado, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.GetAsync(RutaInterna(fecha, claveSala, estado));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, codigoError);
    }

    /// <summary>
    /// REC-002, REC-004 y REC-006: Farmacia, Almacén y Trabajo Social consultan el programa de una
    /// fecha con los campos del contrato, en el mismo orden.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Farmacia)]
    [InlineData(CuentasPrueba.ServicioAlm)]
    [InlineData(CuentasPrueba.ServicioTs)]
    public async Task ConsultarProgramaExterno_PorFecha_DaElContrato(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync($"{Rutas.ProgramaExterno}?fecha={ProgramaDiaPrueba.Fecha}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cirugias = (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugias)).EnumerateArray().ToList();
        Assert.Equal(TodasDelDia, string.Join(',', cirugias.Select(c => c.GetProperty("folioCirugia").GetString())));
        var campos = cirugias[0].EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(["folioCirugia", "pacienteUuid", "claveSala", "procedimiento", "inicioProgramado", "finProgramado", "estado"], campos);
        Assert.Equal(EstadosCirugia.Suspendida, cirugias[1].GetProperty("estado").GetString());
    }

    /// <summary>REC-002: sin fecha o con una fecha no válida, 400 en el formato anterior que acordaron FAR, ALM y TS.</summary>
    [Theory]
    [InlineData(CuentasPrueba.Farmacia, "")]
    [InlineData(CuentasPrueba.ServicioTs, "?fecha=2026-13-01")]
    public async Task ConsultarProgramaExterno_FechaInvalida_400(string cuenta, string consulta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(Rutas.ProgramaExterno + consulta);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(Mensajes.FechaInvalida, Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray()).GetString());
    }

    /// <summary>
    /// El programa interno es del personal; el externo, de las cuentas de servicio de Farmacia,
    /// Almacén y Trabajo Social.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioCe, Rutas.Programa)]
    [InlineData(CuentasPrueba.ServicioCe, Rutas.ProgramaExterno + "?fecha=" + ProgramaDiaPrueba.Fecha)]
    [InlineData(CuentasPrueba.Circulante, Rutas.ProgramaExterno + "?fecha=" + ProgramaDiaPrueba.Fecha)]
    [InlineData(CuentasPrueba.ServicioCe, Rutas.Cirugias + "/" + ProgramaDiaPrueba.Primera + "/ficha")]
    public async Task Programa_RolSinPermiso_403(string cuenta, string ruta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(ruta);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData(Rutas.Programa)]
    [InlineData(Rutas.ProgramaExterno + "?fecha=" + ProgramaDiaPrueba.Fecha)]
    [InlineData(Rutas.Cirugias + "/" + ProgramaDiaPrueba.Primera + "/ficha")]
    public async Task Programa_SinToken_401(string ruta)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.GetAsync(ruta);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static string Resumir(JsonElement avance)
    {
        var registrado = new[] { "conteo", "anestesia", "nota", "entrega" }
            .Where(dato => avance.GetProperty(dato + (dato == "conteo" ? "Registrado" : "Registrada")).GetBoolean());
        return string.Join('|', Texto(avance.GetProperty("rolesEquipo")), Texto(avance.GetProperty("encargado")),
            Texto(avance.GetProperty("resultadoVerificacion")), Texto(avance.GetProperty("fases")), string.Join(',', registrado)).TrimEnd();
    }

    /// <summary>Una lista, separada por comas; un texto, o "" si va en null.</summary>
    private static string Texto(JsonElement valor) => valor.ValueKind == JsonValueKind.Array
        ? string.Join(',', valor.EnumerateArray().Select(v => v.GetString()))
        : valor.GetString() ?? string.Empty;

    private static string RutaInterna(string fecha, string? claveSala, string? estado)
    {
        var filtros = new List<string> { $"fecha={fecha}" };
        if (claveSala is not null)
        {
            filtros.Add($"claveSala={claveSala}");
        }

        if (estado is not null)
        {
            filtros.Add($"estado={estado}");
        }

        return $"{Rutas.Programa}?{string.Join('&', filtros)}";
    }
}
