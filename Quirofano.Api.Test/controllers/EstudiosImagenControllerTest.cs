using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-12: estudios de imagen durante la cirugía. Una prueba por caso de uso, por los controllers.</summary>
public class EstudiosImagenControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-12.1: el cirujano pide una fluoroscopía o una radiografía portátil; Imagenología la recibe
    /// con la sala al inicio de las indicaciones (ENV-016) y el estudio queda con su folio.
    /// </summary>
    [Theory]
    [InlineData(EstudiosImagenPrueba.EnCurso, EstudiosImagen.Fluoroscopia, "Control de reducción de fractura de fémur")]
    [InlineData(EstudiosImagenPrueba.ParaRadiografia, EstudiosImagen.RadiografiaPortatil, "  Verificar posición del clavo  ")]
    public async Task PedirEstudio_DuranteLaCirugia_LlegaAImagenologia(string folio, string estudio, string indicaciones)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Imagen);

        using var respuesta = await cirujano.PostAsync(Rutas.EstudiosImagen(folio), ApiCliente.CuerpoEstudioImagen(
            new { estudio, indicaciones, cirujanoUuid = EstudiosImagenPrueba.CirujanoUuid }));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.EstudioImagen);
        var folioImagenologia = pedido.GetProperty("folioImagenologia").GetString()!;
        var enImagenologia = ModulosFalsos.SolicitudesImagen[folioImagenologia["IMG-".Length..]];
        Assert.Equal(folio, enImagenologia.GetProperty("folioReferencia").GetString());
        Assert.Equal(estudio, enImagenologia.GetProperty("estudio").GetString());
        Assert.Equal(EstudiosImagen.Prioridad, enImagenologia.GetProperty("prioridad").GetString());
        Assert.Equal(EstudiosImagenPrueba.CirujanoUuid, enImagenologia.GetProperty("medicoSolicitanteUuid").GetString());
        Assert.Equal($"Sala {EstudiosImagenPrueba.Sala}. {indicaciones.Trim()}", enImagenologia.GetProperty("indicaciones").GetString());
        Assert.Equal(indicaciones.Trim(), pedido.GetProperty("indicaciones").GetString());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Imagen), pedido.GetProperty("responsable").GetString());
        Assert.Equal("2026-12-10T02:00:00", pedido.GetProperty("solicitadoEn").GetString());
        var consulta = await EstudiosAsync(cirujano, folio);
        var guardado = Assert.Single(consulta.GetProperty("estudios").EnumerateArray());
        Assert.Equal(folioImagenologia, guardado.GetProperty("folioImagenologia").GetString());
        Assert.Equal(EstudiosImagenPrueba.CirujanoUuid, Assert.Single(consulta.GetProperty("cirujanos").EnumerateArray()).GetProperty("personalUuid").GetString());
        using var confirmar = await cirujano.GetAsync(Rutas.EstudioImagen(folio, folioImagenologia));
        var confirmacion = await ApiCliente.AtributosAsync(confirmar, TiposRespuesta.ConfirmacionEstudioImagen);
        Assert.True(confirmacion.GetProperty("recibida").GetBoolean());
        Assert.True(confirmacion.GetProperty("coincide").GetBoolean());
    }

    /// <summary>
    /// QX-12.1: sin estudio del catálogo, sin indicaciones o sin un cirujano del equipo se rechaza;
    /// tampoco se pide si la cirugía no se prepara ni está en curso, o no existe; si Imagenología no
    /// lo recibe, 503. Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData(EstudiosImagenPrueba.SinCambios, "TOMOGRAFIA", "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.EstudioImagenInvalido)]
    [InlineData(EstudiosImagenPrueba.SinCambios, null, "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.EstudioImagenInvalido)]
    [InlineData(EstudiosImagenPrueba.SinCambios, EstudiosImagen.Fluoroscopia, "   ", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.IndicacionesEstudioInvalidas)]
    [InlineData(EstudiosImagenPrueba.SinCambios, EstudiosImagen.Fluoroscopia, null, EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.IndicacionesEstudioInvalidas)]
    [InlineData(EstudiosImagenPrueba.SinCambios, EstudiosImagen.Fluoroscopia, "Control", null, HttpStatusCode.BadRequest, CodigosError.CirujanoInvalido)]
    [InlineData(EstudiosImagenPrueba.SinCambios, EstudiosImagen.Fluoroscopia, "Control", EstudiosImagenPrueba.AnestesiologoUuid, HttpStatusCode.BadRequest, CodigosError.CirujanoInvalido)]
    [InlineData(EstudiosImagenPrueba.Terminada, EstudiosImagen.Fluoroscopia, "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData(EstudiosImagenPrueba.ImagenologiaCaida, EstudiosImagen.Fluoroscopia, "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.ServiceUnavailable, CodigosError.ImagenologiaNoDisponible)]
    [InlineData("QX-T-9999", EstudiosImagen.Fluoroscopia, "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", EstudiosImagen.Fluoroscopia, "Control", EstudiosImagenPrueba.CirujanoUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task PedirEstudio_Invalido_NoSeGuarda(
        string folio, string? estudio, string? indicaciones, string? cirujanoUuid, HttpStatusCode status, string codigoError)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Imagen);

        using var respuesta = await cirujano.PostAsync(Rutas.EstudiosImagen(folio), ApiCliente.CuerpoEstudioImagen(new { estudio, indicaciones, cirujanoUuid }));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        using var consulta = await cirujano.GetAsync(Rutas.EstudiosImagen(folio));
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var estudios = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.EstudiosImagenCirugia);
        Assert.Equal(0, estudios.GetProperty("estudios").GetArrayLength());
    }

    /// <summary>
    /// QX-12.2: Imagenología confirma qué estudio tiene y en qué estado (ENV-017). Si no conoce el
    /// folio, no lo recibió; si tiene otro estudio, no sabe qué se le pidió.
    /// </summary>
    [Theory]
    [InlineData(EstudiosImagenPrueba.FolioCoincide, true, EstudiosImagen.Fluoroscopia, true)]
    [InlineData(EstudiosImagenPrueba.FolioNoCoincide, true, EstudiosImagen.RadiografiaPortatil, false)]
    [InlineData(EstudiosImagenPrueba.FolioPerdido, false, null, false)]
    public async Task ConfirmarEstudio_ConImagenologia_DiceQueRecibio(string folioImagenologia, bool recibida, string? estudioRecibido, bool coincide)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Imagen);

        using var respuesta = await cirujano.GetAsync(Rutas.EstudioImagen(EstudiosImagenPrueba.ConEstudios, folioImagenologia));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var confirmacion = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ConfirmacionEstudioImagen);
        Assert.Equal(EstudiosImagen.Fluoroscopia, confirmacion.GetProperty("estudioPedido").GetString());
        Assert.Equal(recibida, confirmacion.GetProperty("recibida").GetBoolean());
        Assert.Equal(estudioRecibido, confirmacion.GetProperty("estudioRecibido").GetString());
        Assert.Equal(coincide, confirmacion.GetProperty("coincide").GetBoolean());
        Assert.Equal(recibida ? "PROGRAMADA" : null, confirmacion.GetProperty("estadoImagenologia").GetString());
        Assert.Equal(recibida ? ModulosFalsos.FechaImagenologia : null, confirmacion.GetProperty("fechaActualizacion").GetString());
    }

    /// <summary>QX-12.2: no se consulta un folio que no se pidió para la cirugía; si Imagenología no responde, 503.</summary>
    [Theory]
    [InlineData(EstudiosImagenPrueba.ConEstudios, ModulosFalsos.FolioImagenCaida, HttpStatusCode.ServiceUnavailable, CodigosError.ImagenologiaNoDisponible)]
    [InlineData(EstudiosImagenPrueba.SinCambios, EstudiosImagenPrueba.FolioCoincide, HttpStatusCode.NotFound, CodigosError.EstudioImagenNoEncontrado)]
    [InlineData(EstudiosImagenPrueba.ConEstudios, "IMG-T-FOLIO-DE-MAS-DE-CUARENTA-CARACTERES-0001", HttpStatusCode.NotFound, CodigosError.EstudioImagenNoEncontrado)]
    [InlineData("QX-T-9999", EstudiosImagenPrueba.FolioCoincide, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task ConfirmarEstudio_Invalido_Rechaza(string folio, string folioImagenologia, HttpStatusCode status, string codigoError)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Imagen);

        using var respuesta = await cirujano.GetAsync(Rutas.EstudioImagen(folio, folioImagenologia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
    }

    /// <summary>Solo el cirujano pide y confirma estudios de imagen (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Sangre)]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task EstudiosImagen_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = EstudiosImagenPrueba.ConEstudios;

        using var consulta = await cliente.GetAsync(Rutas.EstudiosImagen(folio));
        using var confirmacion = await cliente.GetAsync(Rutas.EstudioImagen(folio, EstudiosImagenPrueba.FolioCoincide));
        using var pedido = await cliente.PostAsync(Rutas.EstudiosImagen(folio), ApiCliente.CuerpoEstudioImagen(
            new { estudio = EstudiosImagen.Fluoroscopia, indicaciones = "Control", cirujanoUuid = EstudiosImagenPrueba.CirujanoUuid }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(confirmacion, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData(EstudiosImagenPrueba.ConEstudios)]
    public async Task EstudiosImagen_SinToken_401(string folio)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.EstudiosImagen(folio));
        using var confirmacion = await cliente.GetAsync(Rutas.EstudioImagen(folio, EstudiosImagenPrueba.FolioCoincide));
        using var pedido = await cliente.PostAsync(Rutas.EstudiosImagen(folio), ApiCliente.CuerpoEstudioImagen(new { estudio = EstudiosImagen.Fluoroscopia }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(confirmacion, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static async Task<JsonElement> EstudiosAsync(HttpClient cliente, string folio)
    {
        using var respuesta = await cliente.GetAsync(Rutas.EstudiosImagen(folio));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.EstudiosImagenCirugia);
    }
}
