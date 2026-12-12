using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-14: el equipo quirúrgico registra incidencias y eventos adversos de una cirugía.</summary>
public class IncidenciasControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string Ocurrio = "2026-12-10T01:30:00";
    private const string Descripcion = "Reacción alérgica cutánea al antibiótico profiláctico";

    /// <summary>
    /// QX-14.1: Expediente recibe el documento según ENV-002 y la incidencia queda guardada con su
    /// folio. La registra cualquier rol del equipo quirúrgico, en cualquier estado de la cirugía.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano, IncidenciasPrueba.EnCurso, "EVENTO_ADVERSO", IncidenciasPrueba.CirujanoUuid)]
    [InlineData(CuentasPrueba.Anestesia, IncidenciasPrueba.Suspendida, "SUSPENSION", IncidenciasPrueba.CirujanoUuid)]
    [InlineData(CuentasPrueba.Apoyo, IncidenciasPrueba.Terminada, "CUASIFALLA", IncidenciasPrueba.AyudanteUuid)]
    public async Task Registrar_ExpedienteLaRecibe_SeGuarda(string cuenta, string folioCirugia, string tipo, string autor)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.PostAsync(Rutas.Incidencias(folioCirugia), Cuerpo(tipo, $" {Descripcion} ", Ocurrio, autor));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var incidencia = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Incidencia);
        var referencia = $"{folioCirugia}-INC-001";
        Assert.Equal($"EXP-DOC-{referencia}", incidencia.GetProperty("folioDocumento").GetString());
        Assert.Equal(TokenSeguridad.Personal(cuenta), incidencia.GetProperty("responsable").GetString());
        var documento = Assert.Single(ModulosFalsos.Documentos[referencia]);
        Assert.Equal("INCIDENCIA_QUIRURGICA", documento.GetProperty("tipoDocumento").GetString());
        Assert.Equal(autor, documento.GetProperty("autorPersonalUuid").GetString());
        var contenido = documento.GetProperty("contenido");
        Assert.Equal(tipo, contenido.GetProperty("tipoIncidencia").GetString());
        Assert.Equal(Descripcion, contenido.GetProperty("descripcion").GetString());
        Assert.Equal(Ocurrio, contenido.GetProperty("fechaHora").GetString());
        Assert.Equal([$"{tipo}|{Descripcion}|EXP-DOC-{referencia}"], await IncidenciasGuardadas.ConsultarAsync(factory, folioCirugia));
    }

    /// <summary>QX-14.1: cada incidencia de una cirugía lleva su propio folio de documento.</summary>
    [Theory]
    [InlineData(IncidenciasPrueba.DosIncidencias, "FALLA_EQUIPO", "EVENTO_CENTINELA")]
    public async Task Registrar_DosEnLaMismaCirugia_CadaUnaConSuFolio(string folioCirugia, string primera, string segunda)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var una = await cliente.PostAsync(Rutas.Incidencias(folioCirugia), Cuerpo(primera, "Uno", Ocurrio, IncidenciasPrueba.CirujanoUuid));
        using var otra = await cliente.PostAsync(Rutas.Incidencias(folioCirugia), Cuerpo(segunda, "Dos", Ocurrio, IncidenciasPrueba.CirujanoUuid));

        Assert.Equal(HttpStatusCode.Created, una.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otra.StatusCode);
        Assert.Equal(
            [$"{primera}|Uno|EXP-DOC-{folioCirugia}-INC-001", $"{segunda}|Dos|EXP-DOC-{folioCirugia}-INC-002"],
            await IncidenciasGuardadas.ConsultarAsync(factory, folioCirugia));
    }

    /// <summary>
    /// QX-14.2: sin descripción, con un tipo que no existe, con una fecha inválida o reportada por
    /// quien no es del equipo, se rechaza y no se guarda nada.
    /// </summary>
    [Theory]
    [InlineData("EVENTO_ADVERSO", null, Ocurrio, IncidenciasPrueba.CirujanoUuid, Mensajes.DescripcionIncidenciaInvalida)]
    [InlineData("EVENTO_ADVERSO", "   ", Ocurrio, IncidenciasPrueba.CirujanoUuid, Mensajes.DescripcionIncidenciaInvalida)]
    [InlineData("EVENTO_ADVERSO", "501", Ocurrio, IncidenciasPrueba.CirujanoUuid, Mensajes.DescripcionIncidenciaInvalida)]
    [InlineData("INCENDIO", Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid, Mensajes.TipoIncidenciaInvalido)]
    [InlineData(null, Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid, Mensajes.TipoIncidenciaInvalido)]
    [InlineData("OTRA", Descripcion, null, IncidenciasPrueba.CirujanoUuid, Mensajes.FechaIncidenciaInvalida)]
    [InlineData("OTRA", Descripcion, "2026-12-10T02:00:01", IncidenciasPrueba.CirujanoUuid, Mensajes.FechaIncidenciaInvalida)]
    [InlineData("OTRA", Descripcion, "2026-12-10T01:30:00Z", IncidenciasPrueba.CirujanoUuid, Mensajes.FechaIncidenciaInvalida)]
    [InlineData("OTRA", Descripcion, Ocurrio, null, Mensajes.FaltaAutorIncidencia)]
    [InlineData("OTRA", Descripcion, Ocurrio, IncidenciasPrueba.FueraDelEquipoUuid, "no es parte del equipo")]
    public async Task Registrar_Invalida_400(string? tipo, string? descripcion, string? fecha, string? autor, string mensaje)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);
        var texto = descripcion == "501" ? new string('x', 501) : descripcion;

        using var respuesta = await cliente.PostAsync(Rutas.Incidencias(IncidenciasPrueba.SinCambios), Cuerpo(tipo, texto, fecha, autor));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.IncidenciaInvalida);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        await AfirmarSinIncidenciaAsync(IncidenciasPrueba.SinCambios);
    }

    [Theory]
    [InlineData("QX-T-1499")]
    [InlineData("QX-T-folio-demasiado-largo-para-la-columna")]
    public async Task Registrar_CirugiaQueNoExiste_404(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        using var respuesta = await cliente.PostAsync(
            Rutas.Incidencias(folioCirugia), Cuerpo("OTRA", Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
    }

    /// <summary>
    /// QX-14.1: si Expediente no la recibe, 503 y no se guarda. El número de folio no se reutiliza,
    /// para que Expediente no descarte la siguiente como repetida.
    /// </summary>
    [Theory]
    [InlineData(IncidenciasPrueba.ExpedienteNoRecibe)]
    public async Task Registrar_ExpedienteNoLaRecibe_503(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);
        var cuerpo = () => Cuerpo("OTRA", Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid);

        using var primera = await cliente.PostAsync(Rutas.Incidencias(folioCirugia), cuerpo());
        using var segunda = await cliente.PostAsync(Rutas.Incidencias(folioCirugia), cuerpo());

        await ErroresEsperados.AfirmarAsync(primera, HttpStatusCode.ServiceUnavailable, CodigosError.ExpedienteNoDisponible);
        await ErroresEsperados.AfirmarAsync(segunda, HttpStatusCode.ServiceUnavailable, CodigosError.ExpedienteNoDisponible);
        Assert.Single(ModulosFalsos.Documentos[$"{folioCirugia}-INC-001"]);
        Assert.Single(ModulosFalsos.Documentos[$"{folioCirugia}-INC-002"]);
        Assert.Empty(await IncidenciasGuardadas.ConsultarAsync(factory, folioCirugia));
    }

    [Theory]
    [InlineData(CuentasPrueba.SalasJefe)]
    [InlineData(CuentasPrueba.SalasLimpieza)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Incidencias_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.PostAsync(
            Rutas.Incidencias(IncidenciasPrueba.SinCambios), Cuerpo("OTRA", Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await AfirmarSinIncidenciaAsync(IncidenciasPrueba.SinCambios);
    }

    [Theory]
    [InlineData(IncidenciasPrueba.SinCambios)]
    public async Task Incidencias_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.PostAsync(
            Rutas.Incidencias(folioCirugia), Cuerpo("OTRA", Descripcion, Ocurrio, IncidenciasPrueba.CirujanoUuid));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await AfirmarSinIncidenciaAsync(folioCirugia);
    }

    private static StringContent Cuerpo(string? tipo, string? descripcion, string? fecha, string? autor) =>
        ApiCliente.Json(JsonSerializer.Serialize(new
        {
            data = new { type = TiposRespuesta.Incidencia, attributes = new { tipo, descripcion, fechaHora = fecha, autorUuid = autor } },
        }));

    private async Task AfirmarSinIncidenciaAsync(string folioCirugia)
    {
        Assert.DoesNotContain(ModulosFalsos.Documentos.Keys, referencia => referencia.StartsWith($"{folioCirugia}-INC", StringComparison.Ordinal));
        Assert.Empty(await IncidenciasGuardadas.ConsultarAsync(factory, folioCirugia));
    }
}
