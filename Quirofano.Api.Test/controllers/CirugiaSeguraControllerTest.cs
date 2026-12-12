using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-07: lista de verificación de cirugía segura. Una prueba por caso de uso, por los controllers.</summary>
public class CirugiaSeguraControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>En los [InlineData], TODOS son todos los puntos de la fase; si no, van separados por comas.</summary>
    private const string Todos = "TODOS";

    private const string HoraRegistro = "2026-12-10T02:00:00";

    private static List<string>? Puntos(string fase, string? puntos) => puntos switch
    {
        null => null,
        Todos => CirugiaSegura.Puntos[fase],
        "" => [],
        _ => [.. puntos.Split(',')],
    };

    /// <summary>
    /// QX-07.1: la circulante registra entrada, pausa quirúrgica y salida en orden, cada una con
    /// todos sus puntos; la pausa pasa la cirugía a en curso.
    /// </summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.Completa)]
    public async Task RegistrarFases_EnOrden_QuedanLasTres(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);
        var inicial = await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia);
        Assert.Equal(CirugiaSegura.Entrada, inicial.GetProperty("siguienteFase").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, inicial.GetProperty("conteo").ValueKind);
        var estados = new List<string>();

        foreach (var fase in CirugiaSegura.Fases)
        {
            using var respuesta = await cliente.PostAsync(Rutas.Fase(folioCirugia, fase), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[fase]));

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var registrada = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.FaseCirugiaSegura);
            Assert.Equal(fase, registrada.GetProperty("fase").GetString());
            Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Circulante), registrada.GetProperty("responsable").GetString());
            Assert.Equal(HoraRegistro, registrada.GetProperty("registradaEn").GetString());
            estados.Add(registrada.GetProperty("estadoCirugia").GetString()!);
        }

        Assert.Equal([EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso, EstadosCirugia.EnCurso], estados);
        var final = await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, final.GetProperty("siguienteFase").ValueKind);
        Assert.Equal(CirugiaSegura.Fases, await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
        Assert.All(final.GetProperty("fases").EnumerateArray(), fase =>
            Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Circulante), fase.GetProperty("responsable").GetString()));
    }

    /// <summary>QX-07.1: una fase solo se registra con todos sus puntos confirmados; tampoco se aceptan puntos de otra fase ni fases que no existen.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.SinEntrada, CirugiaSegura.Entrada, "IDENTIDAD_CONFIRMADA,SITIO_MARCADO", HttpStatusCode.BadRequest, CodigosError.PuntosSinConfirmar)]
    [InlineData(CirugiaSeguraPrueba.SinEntrada, CirugiaSegura.Entrada, "", HttpStatusCode.BadRequest, CodigosError.PuntosSinConfirmar)]
    [InlineData(CirugiaSeguraPrueba.SinEntrada, CirugiaSegura.Entrada, null, HttpStatusCode.BadRequest, CodigosError.PuntosSinConfirmar)]
    [InlineData(CirugiaSeguraPrueba.SinEntrada, "INCISION", Todos, HttpStatusCode.BadRequest, CodigosError.FaseInvalida)]
    [InlineData(CirugiaSeguraPrueba.Programada, CirugiaSegura.Entrada, Todos, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-2026-999999", CirugiaSegura.Entrada, Todos, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", CirugiaSegura.Entrada, Todos, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task RegistrarFase_Incompleta_SeRechazaSinCambios(
        string folioCirugia, string fase, string? puntos, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);
        var confirmados = fase == "INCISION" ? CirugiaSegura.Puntos[CirugiaSegura.Entrada] : Puntos(fase, puntos);

        using var respuesta = await cliente.PostAsync(Rutas.Fase(folioCirugia, fase), ApiCliente.CuerpoFase(confirmados));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        if (status != HttpStatusCode.NotFound)
        {
            Assert.Empty(await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
        }
    }

    /// <summary>Un punto de la pausa no completa la entrada aunque vengan todos los de la entrada.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.SinEntrada, CirugiaSegura.Entrada, "EQUIPO_PRESENTADO")]
    public async Task RegistrarFase_ConPuntoDeOtraFase_SeRechaza(string folioCirugia, string fase, string ajeno)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(
            Rutas.Fase(folioCirugia, fase), ApiCliente.CuerpoFase([.. CirugiaSegura.Puntos[fase], ajeno]));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.PuntosSinConfirmar);
        Assert.Empty(await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
    }

    /// <summary>QX-07.2: no se registra la pausa quirúrgica sin la entrada completa.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.SinEntrada)]
    public async Task RegistrarPausa_SinEntrada_SeRechaza(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(
            Rutas.Fase(folioCirugia, CirugiaSegura.PausaQuirurgica), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[CirugiaSegura.PausaQuirurgica]));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.FaseAnteriorPendiente);
        var lista = await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia);
        Assert.Equal(EstadosCirugia.EnPreparacion, lista.GetProperty("estadoCirugia").GetString());
        Assert.Empty(await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
    }

    /// <summary>QX-07.3: no se registra la salida sin la pausa quirúrgica completa.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.ConEntrada)]
    public async Task RegistrarSalida_SinPausa_SeRechaza(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(
            Rutas.Fase(folioCirugia, CirugiaSegura.Salida), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[CirugiaSegura.Salida]));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.FaseAnteriorPendiente);
        Assert.Equal([CirugiaSegura.Entrada], await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
    }

    /// <summary>QX-07.4: la misma fase no se registra dos veces; la primera se conserva.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.ConEntrada, CirugiaSegura.Entrada)]
    [InlineData(CirugiaSeguraPrueba.ConPausa, CirugiaSegura.PausaQuirurgica)]
    [InlineData(CirugiaSeguraPrueba.ConPausa, CirugiaSegura.Entrada)]
    public async Task RegistrarFase_DosVeces_SeRechaza(string folioCirugia, string fase)
    {
        var antes = await ApiCliente.FasesRegistradasAsync(factory, folioCirugia);
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(Rutas.Fase(folioCirugia, fase), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[fase]));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.FaseYaRegistrada);
        Assert.Equal(antes, await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
        var registrada = (await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia)).GetProperty("fases").EnumerateArray()
            .Single(f => f.GetProperty("fase").GetString() == fase);
        Assert.Equal(CirugiaSeguraPrueba.Responsable, registrada.GetProperty("responsable").GetString());
    }

    /// <summary>QX-07.5: se registra el conteo de gasas e instrumental con el instrumental que no se utilizó; un recuento reemplaza al anterior.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.Conteo, "20|18|40|38|5", false, "20|20|40|40|5", true)]
    public async Task RegistrarConteo_GuardaElInstrumentalNoUtilizado(
        string folioCirugia, string primero, bool primeroCorrecto, string recuento, bool recuentoCorrecto)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PutAsync(Rutas.Conteo(folioCirugia), ApiCliente.CuerpoConteo(primero));
        using var segunda = await cliente.PutAsync(Rutas.Conteo(folioCirugia), ApiCliente.CuerpoConteo(recuento));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var conteo = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ConteoQuirurgico);
        Assert.Equal(primeroCorrecto, conteo.GetProperty("cuentaCorrecta").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        var guardado = (await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia)).GetProperty("conteo");
        var cantidades = recuento.Split('|').Select(int.Parse).ToList();
        Assert.Equal(cantidades[0], guardado.GetProperty("gasasEntregadas").GetInt32());
        Assert.Equal(cantidades[1], guardado.GetProperty("gasasContadas").GetInt32());
        Assert.Equal(cantidades[2], guardado.GetProperty("instrumentalEntregado").GetInt32());
        Assert.Equal(cantidades[3], guardado.GetProperty("instrumentalContado").GetInt32());
        Assert.Equal(cantidades[4], guardado.GetProperty("instrumentalNoUtilizado").GetInt32());
        Assert.Equal(recuentoCorrecto, guardado.GetProperty("cuentaCorrecta").GetBoolean());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Circulante), guardado.GetProperty("responsable").GetString());
        Assert.Equal(HoraRegistro, guardado.GetProperty("registradoEn").GetString());
    }

    /// <summary>QX-07.5: un conteo inválido, de una cirugía que no está en curso o que no existe, no se guarda.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.ConPausa, "10|10|5|5|6", HttpStatusCode.BadRequest, CodigosError.ConteoInvalido)]
    [InlineData(CirugiaSeguraPrueba.ConPausa, "-1|0|5|5|0", HttpStatusCode.BadRequest, CodigosError.ConteoInvalido)]
    [InlineData(CirugiaSeguraPrueba.ConPausa, "10|10|1001|5|0", HttpStatusCode.BadRequest, CodigosError.ConteoInvalido)]
    [InlineData(CirugiaSeguraPrueba.ConEntrada, "10|10|5|5|0", HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-2026-999999", "10|10|5|5|0", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", "10|10|5|5|0", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task RegistrarConteo_Invalido_NoSeGuarda(string folioCirugia, string conteo, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PutAsync(Rutas.Conteo(folioCirugia), ApiCliente.CuerpoConteo(conteo));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        if (status != HttpStatusCode.NotFound)
        {
            Assert.Equal(System.Text.Json.JsonValueKind.Null,
                (await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia)).GetProperty("conteo").ValueKind);
        }
    }

    /// <summary>Un conteo sin cantidades no se guarda.</summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.ConPausa, """{"data":{"type":"conteoQuirurgico","attributes":{"gasasEntregadas":10}}}""")]
    public async Task RegistrarConteo_SinCantidades_SeRechaza(string folioCirugia, string cuerpo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PutAsync(Rutas.Conteo(folioCirugia), ApiCliente.Json(cuerpo));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.ConteoInvalido);
    }

    /// <summary>
    /// QX-07.6: la cirugía se termina solo con la salida registrada y la cuenta de gasas e
    /// instrumental correcta; si no, sigue en curso.
    /// </summary>
    [Theory]
    [InlineData(CirugiaSeguraPrueba.ListaParaTerminar, HttpStatusCode.OK, null, EstadosCirugia.Terminada)]
    [InlineData(CirugiaSeguraPrueba.SinSalida, HttpStatusCode.Conflict, CodigosError.SalidaPendiente, EstadosCirugia.EnCurso)]
    [InlineData(CirugiaSeguraPrueba.GasaFaltante, HttpStatusCode.Conflict, CodigosError.CuentaIncorrecta, EstadosCirugia.EnCurso)]
    [InlineData(CirugiaSeguraPrueba.SinConteo, HttpStatusCode.Conflict, CodigosError.CuentaIncorrecta, EstadosCirugia.EnCurso)]
    [InlineData(CirugiaSeguraPrueba.Programada, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido, EstadosCirugia.Programada)]
    [InlineData("QX-2026-999999", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, null)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada, null)]
    public async Task TerminarCirugia_RevisaSalidaYCuenta(string folioCirugia, HttpStatusCode status, string? codigoError, string? estadoFinal)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(Rutas.Terminacion(folioCirugia), null);

        if (codigoError is null)
        {
            Assert.Equal(status, respuesta.StatusCode);
            var terminada = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Cirugia);
            Assert.Equal(folioCirugia, terminada.GetProperty("folioCirugia").GetString());
            Assert.Equal(EstadosCirugia.Terminada, terminada.GetProperty("estado").GetString());
        }
        else
        {
            await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        }

        if (estadoFinal is not null)
        {
            Assert.Equal(estadoFinal, (await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia)).GetProperty("estadoCirugia").GetString());
        }
    }

    [Theory]
    [InlineData("QX-2026-999999")]
    [InlineData("QX-2026-999999-FOLIO-LARGO")]
    public async Task ConsultarCirugiaSegura_NoExiste_404(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.GetAsync(Rutas.CirugiaSegura(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
    }

    /// <summary>Solo enfermería quirúrgica aplica la cirugía segura (equipo.md, "Roles"); el cirujano y un módulo externo reciben 403.</summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task CirugiaSegura_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = CirugiaSeguraPrueba.ConEntrada;

        using var consulta = await cliente.GetAsync(Rutas.CirugiaSegura(folio));
        using var fase = await cliente.PostAsync(
            Rutas.Fase(folio, CirugiaSegura.PausaQuirurgica), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[CirugiaSegura.PausaQuirurgica]));
        using var conteo = await cliente.PutAsync(Rutas.Conteo(folio), ApiCliente.CuerpoConteo("1|1|1|1|0"));
        using var terminacion = await cliente.PostAsync(Rutas.Terminacion(folio), null);

        foreach (var respuesta in new List<HttpResponseMessage> { consulta, fase, conteo, terminacion })
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        }

        Assert.Equal([CirugiaSegura.Entrada], await ApiCliente.FasesRegistradasAsync(factory, folio));
    }

    [Theory]
    [InlineData(CirugiaSeguraPrueba.ConEntrada)]
    public async Task Cirugias_SinToken_401(string folio)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.CirugiaSegura(folio));
        using var fase = await cliente.PostAsync(Rutas.Fase(folio, CirugiaSegura.PausaQuirurgica), ApiCliente.CuerpoFase([]));
        using var conteo = await cliente.PutAsync(Rutas.Conteo(folio), ApiCliente.CuerpoConteo("1|1|1|1|0"));
        using var terminacion = await cliente.PostAsync(Rutas.Terminacion(folio), null);

        foreach (var respuesta in new List<HttpResponseMessage> { consulta, fase, conteo, terminacion })
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        }
    }
}
