using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-13: entregar al paciente a recuperación. Una prueba por caso de uso, por los controllers.</summary>
public class EntregaControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string HoraSalida = "2026-12-10T02:00:00";
    private const string Indicaciones = "Ayuno 6 horas, vigilar herida quirúrgica";

    /// <summary>
    /// QX-13.1: la circulante entrega al paciente de una cirugía terminada; Piso recibe el ingreso
    /// con la reserva de cama (null si el paciente ya estaba hospitalizado) y se guarda su folio.
    /// </summary>
    [Theory]
    [InlineData(EntregaPrueba.ConReserva, "PH-RC-" + EntregaPrueba.ConReserva, "GENERAL")]
    [InlineData(EntregaPrueba.SinReserva, null, "REGIONAL")]
    public async Task Entregar_CirugiaTerminada_PisoLaRecibe(string folioCirugia, string? folioReserva, string tipoAnestesia)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await circulante.PostAsync(
            Rutas.Entrega(folioCirugia), ApiCliente.CuerpoEntrega(tipoAnestesia, $"  {Indicaciones} ", EntregaPrueba.CirculanteUuid));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var entrega = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.EntregaRecuperacion);
        Assert.StartsWith("PH-ING-", entrega.GetProperty("folioIngreso").GetString());
        Assert.Equal(folioReserva, entrega.GetProperty("folioReserva").ValueKind == JsonValueKind.Null ? null : entrega.GetProperty("folioReserva").GetString());
        Assert.Equal(Indicaciones, entrega.GetProperty("indicacionesPostoperatorias").GetString());
        Assert.Equal(HoraSalida, entrega.GetProperty("horaSalidaSala").GetString());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Circulante), entrega.GetProperty("responsable").GetString());
        var ingreso = Assert.Single(ModulosFalsos.Ingresos[folioCirugia]);
        Assert.Equal("QX", ingreso.GetProperty("moduloOrigen").GetString());
        Assert.Equal(JsonValueKind.String, ingreso.GetProperty("claveOrigen").ValueKind);
        Assert.Equal(folioReserva is null ? JsonValueKind.Null : JsonValueKind.String, ingreso.GetProperty("folioReserva").ValueKind);
        Assert.Equal("Apendicectomía", ingreso.GetProperty("procedimientoRealizado").GetString());
        Assert.Equal(tipoAnestesia, ingreso.GetProperty("tipoAnestesia").GetString());
        Assert.Equal(HoraSalida, ingreso.GetProperty("horaSalidaSala").GetString());
        Assert.Equal(Indicaciones, ingreso.GetProperty("indicacionesPostoperatorias").GetString());
        Assert.Equal(EntregaPrueba.CirculanteUuid, ingreso.GetProperty("entregadoPorUuid").GetString());
        var guardada = (await EntregaAsync(circulante, folioCirugia)).GetProperty("entrega");
        Assert.Equal(entrega.GetProperty("folioIngreso").GetString(), guardada.GetProperty("folioIngreso").GetString());
        Assert.Equal(tipoAnestesia, guardada.GetProperty("tipoAnestesia").GetString());
    }

    /// <summary>Al consultar se ven el estado y solo las circulantes del equipo, que son quienes pueden entregar.</summary>
    [Theory]
    [InlineData(EntregaPrueba.SinCambios)]
    public async Task ConsultarEntrega_MuestraLasCirculantes(string folioCirugia)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        var entrega = await EntregaAsync(circulante, folioCirugia);

        Assert.Equal(EstadosCirugia.Terminada, entrega.GetProperty("estadoCirugia").GetString());
        var persona = Assert.Single(entrega.GetProperty("circulantes").EnumerateArray());
        Assert.Equal(EntregaPrueba.CirculanteUuid, persona.GetProperty("personalUuid").GetString());
        Assert.Equal(EntregaPrueba.NombreCirculante, persona.GetProperty("nombreCompleto").GetString());
        Assert.Equal(JsonValueKind.Null, entrega.GetProperty("entrega").ValueKind);
    }

    /// <summary>QX-13.1: si Piso no tiene la reserva, la rechazó o no responde, no se guarda la entrega.</summary>
    [Theory]
    [InlineData(EntregaPrueba.ReservaNoExiste, HttpStatusCode.Conflict, CodigosError.ReservaCamaNoEncontrada)]
    [InlineData(EntregaPrueba.ReservaRechazada, HttpStatusCode.Conflict, CodigosError.ReservaCamaRechazada)]
    [InlineData(EntregaPrueba.PisoCaido, HttpStatusCode.ServiceUnavailable, CodigosError.PisoNoDisponible)]
    public async Task Entregar_PisoNoLaRecibe_NoSeGuarda(string folioCirugia, HttpStatusCode status, string codigoError)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await circulante.PostAsync(
            Rutas.Entrega(folioCirugia), ApiCliente.CuerpoEntrega("GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Single(ModulosFalsos.Ingresos[folioCirugia]);
        Assert.Equal(JsonValueKind.Null, (await EntregaAsync(circulante, folioCirugia)).GetProperty("entrega").ValueKind);
    }

    /// <summary>
    /// Datos incompletos, quien entrega no es circulante del equipo, la cirugía no está terminada o
    /// no existe: no se avisa a Piso ni se guarda nada.
    /// </summary>
    [Theory]
    [InlineData(EntregaPrueba.SinCambios, "TOTAL", Indicaciones, EntregaPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, null, Indicaciones, EntregaPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", "   ", EntregaPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", null, EntregaPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", "LARGO", EntregaPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", Indicaciones, null, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", Indicaciones, EntregaPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.SinCambios, "GENERAL", Indicaciones, "0193a5b0-0000-7000-8000-00000000ffff", HttpStatusCode.BadRequest, CodigosError.EntregaInvalida)]
    [InlineData(EntregaPrueba.EnCurso, "GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-2026-999999", "GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", "GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task Entregar_Invalida_SeRechaza(
        string folioCirugia, string? tipoAnestesia, string? indicaciones, string? entregadoPor, HttpStatusCode status, string codigoError)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);
        var texto = indicaciones == "LARGO" ? new string('x', Entrega.LargoIndicaciones + 1) : indicaciones;

        using var respuesta = await circulante.PostAsync(Rutas.Entrega(folioCirugia), ApiCliente.CuerpoEntrega(tipoAnestesia, texto, entregadoPor));
        using var consulta = await circulante.GetAsync(Rutas.Entrega(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.False(ModulosFalsos.Ingresos.ContainsKey(folioCirugia));
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var entrega = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.EntregaRecuperacion);
        Assert.Equal(JsonValueKind.Null, entrega.GetProperty("entrega").ValueKind);
    }

    /// <summary>
    /// QX-13.1: el paciente se entrega una sola vez. La segunda entrega lleva la misma claveOrigen,
    /// así que Piso no crea otro ingreso, y Quirófano responde 409.
    /// </summary>
    [Theory]
    [InlineData(EntregaPrueba.DosVeces)]
    public async Task Entregar_DosVeces_LaSegundaSeRechaza(string folioCirugia)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);
        using var cuerpo = ApiCliente.CuerpoEntrega("LOCAL", Indicaciones, EntregaPrueba.CirculanteUuid);
        var json = await cuerpo.ReadAsStringAsync();

        using var primera = await circulante.PostAsync(Rutas.Entrega(folioCirugia), ApiCliente.Json(json));
        using var segunda = await circulante.PostAsync(Rutas.Entrega(folioCirugia), ApiCliente.Json(json));

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        await ErroresEsperados.AfirmarAsync(segunda, HttpStatusCode.Conflict, CodigosError.PacienteYaEntregado);
        var claves = ModulosFalsos.Ingresos[folioCirugia].Select(i => i.GetProperty("claveOrigen").GetString()).Distinct();
        Assert.Single(claves);
        var folio = (await ApiCliente.AtributosAsync(primera, TiposRespuesta.EntregaRecuperacion)).GetProperty("folioIngreso").GetString();
        Assert.Equal(folio, (await EntregaAsync(circulante, folioCirugia)).GetProperty("entrega").GetProperty("folioIngreso").GetString());
    }

    /// <summary>Solo enfermería (la circulante) entrega al paciente (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.EquipoJefe)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Entrega_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = EntregaPrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.Entrega(folio));
        using var entrega = await cliente.PostAsync(
            Rutas.Entrega(folio), ApiCliente.CuerpoEntrega("GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(entrega, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.False(ModulosFalsos.Ingresos.ContainsKey(folio));
    }

    [Theory]
    [InlineData(EntregaPrueba.SinCambios)]
    public async Task Entrega_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Entrega(folioCirugia));
        using var entrega = await cliente.PostAsync(
            Rutas.Entrega(folioCirugia), ApiCliente.CuerpoEntrega("GENERAL", Indicaciones, EntregaPrueba.CirculanteUuid));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(entrega, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static async Task<JsonElement> EntregaAsync(HttpClient cliente, string folioCirugia)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Entrega(folioCirugia));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.EntregaRecuperacion);
    }
}
