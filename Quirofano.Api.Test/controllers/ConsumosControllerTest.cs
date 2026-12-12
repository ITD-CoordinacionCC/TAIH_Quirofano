using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-10: consumos de la cirugía. Una prueba por caso de uso, por los controllers.</summary>
public class ConsumosControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-10.1: la circulante registra material, un medicamento o una unidad de sangre. El material
    /// llega a Almacén (ENV-012) y queda con su folio; la unidad llega a Banco de Sangre como
    /// TRANSFUNDIDA con la hora en UTC (ENV-009); el medicamento solo se registra en Quirófano.
    /// </summary>
    [Theory]
    [InlineData(ConsumosPrueba.Material, Consumos.Material, "ALM-GASA-10X10", null, 20, null, null)]
    [InlineData(ConsumosPrueba.Medicamento, Consumos.Medicamento, null, " Cefazolina 1 g ", 2, null, null)]
    [InlineData(ConsumosPrueba.Sangre, Consumos.Sangre, null, null, null, "ENT-T-0002", "0193a5b0-0000-7000-8000-00000000100b")]
    public async Task RegistrarConsumo_AvisaAQuienLoManeja(
        string folio, string tipo, string? claveArticulo, string? descripcion, int? cantidad, string? folioEntrega, string? unidadUid)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Consumos);

        using var respuesta = await circulante.PostAsync(Rutas.Consumos(folio), ApiCliente.CuerpoConsumo(new
        {
            tipo, claveArticulo, descripcion, cantidad, folioEntrega, unidadUid, circulanteUuid = ConsumosPrueba.CirculanteUuid,
        }));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var consumo = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Consumo);
        Assert.Equal(tipo, consumo.GetProperty("tipo").GetString());
        Assert.Equal(descripcion?.Trim(), consumo.GetProperty("descripcion").GetString());
        Assert.Equal(cantidad ?? 1, consumo.GetProperty("cantidad").GetInt32());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Consumos), consumo.GetProperty("responsable").GetString());
        Assert.Equal("2026-12-10T02:00:00", consumo.GetProperty("registradoEn").GetString());
        var almacen = ModulosFalsos.ConsumosAlmacen.Values.Where(c => c.GetProperty("folioReferencia").GetString() == folio).ToList();
        Assert.Equal(tipo == Consumos.Material, almacen.Count == 1);
        Assert.Equal(tipo == Consumos.Material ? "ALM-CON-" : null, consumo.GetProperty("folioAlmacen").GetString()?[..8]);
        Assert.Equal(tipo == Consumos.Sangre, unidadUid is not null && ModulosFalsos.DestinosSangre.ContainsKey(unidadUid));
        if (unidadUid is not null)
        {
            var destino = Assert.Single(ModulosFalsos.DestinosSangre[unidadUid]);
            Assert.Equal("2026-12-10T08:00:00Z", destino.GetProperty("informadoEn").GetString());
            Assert.Equal(Consumos.DestinoTransfundida, destino.GetProperty("destino").GetString());
        }

        var guardado = Assert.Single((await ConsumosAsync(circulante, folio)).GetProperty("consumos").EnumerateArray());
        Assert.Equal(consumo.GetRawText(), guardado.GetRawText());
    }

    /// <summary>
    /// QX-10.1: sin los datos de su tipo, sin una circulante del equipo, con un artículo que Almacén
    /// no tiene o una unidad que Banco de Sangre no reconoce, se rechaza; tampoco si la cirugía no
    /// está en curso ni terminada, o la unidad ya se registró; si el módulo no lo recibe, 503. Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData(ConsumosPrueba.SinCambios, "INSTRUMENTAL", "ALM-1", null, 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, null, null, null, null, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Material, " ", null, 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Material, "ALM-GASA-10X10", null, 0, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Medicamento, null, null, 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Medicamento, null, "Cefazolina", 1000, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Medicamento, null, "Cefazolina", 1, null, null, null, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Sangre, null, null, null, "ENT-T-0003", null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Sangre, null, null, 2, "ENT-T-0003", "0193a5b0-0000-7000-8000-00000000100c", ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Medicamento, null, "Cefazolina", 1, null, null, ConsumosPrueba.CirujanoUuid, HttpStatusCode.BadRequest, CodigosError.ConsumoInvalido)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Material, ModulosFalsos.ArticuloNoExiste, null, 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.NotFound, CodigosError.ArticuloNoEncontrado)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Material, ModulosFalsos.ArticuloAlmacenCaido, null, 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Sangre, null, null, 1, ModulosFalsos.EntregaAjena, "0193a5b0-0000-7000-8000-00000000100d", ConsumosPrueba.CirculanteUuid, HttpStatusCode.BadRequest, CodigosError.UnidadSangreRechazada)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Sangre, null, null, 1, ModulosFalsos.EntregaBancoCaido, "0193a5b0-0000-7000-8000-00000000100e", ConsumosPrueba.CirculanteUuid, HttpStatusCode.ServiceUnavailable, CodigosError.BancoSangreNoDisponible)]
    [InlineData(ConsumosPrueba.SinCambios, Consumos.Sangre, null, null, 1, "ENT-T-0001", ConsumosPrueba.UnidadRegistrada, ConsumosPrueba.CirculanteUuid, HttpStatusCode.Conflict, CodigosError.UnidadSangreYaRegistrada)]
    [InlineData(ConsumosPrueba.EnPreparacion, Consumos.Medicamento, null, "Cefazolina", 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-T-9999", Consumos.Medicamento, null, "Cefazolina", 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", Consumos.Medicamento, null, "Cefazolina", 1, null, null, ConsumosPrueba.CirculanteUuid, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task RegistrarConsumo_Invalido_NoSeGuarda(
        string folio,
        string? tipo,
        string? claveArticulo,
        string? descripcion,
        int? cantidad,
        string? folioEntrega,
        string? unidadUid,
        string? circulanteUuid,
        HttpStatusCode status,
        string codigoError)
    {
        using var circulante = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Consumos);

        using var respuesta = await circulante.PostAsync(Rutas.Consumos(folio), ApiCliente.CuerpoConsumo(new
        {
            tipo, claveArticulo, descripcion, cantidad, folioEntrega, unidadUid, circulanteUuid,
        }));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        using var consulta = await circulante.GetAsync(Rutas.Consumos(folio));
        if (status == HttpStatusCode.NotFound && codigoError == CodigosError.CirugiaNoEncontrada)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var consumos = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.ConsumosCirugia);
        Assert.Equal(0, consumos.GetProperty("consumos").GetArrayLength());
        Assert.Equal(ConsumosPrueba.CirculanteUuid, Assert.Single(consumos.GetProperty("circulantes").EnumerateArray()).GetProperty("personalUuid").GetString());
    }

    /// <summary>Solo enfermería (la circulante) registra consumos (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Imagen)]
    [InlineData(CuentasPrueba.Sangre)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Consumos_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = ConsumosPrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.Consumos(folio));
        using var registro = await cliente.PostAsync(Rutas.Consumos(folio), ApiCliente.CuerpoConsumo(new
        {
            tipo = Consumos.Medicamento, descripcion = "Cefazolina", cantidad = 1, circulanteUuid = ConsumosPrueba.CirculanteUuid,
        }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData(ConsumosPrueba.SinCambios)]
    public async Task Consumos_SinToken_401(string folio)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Consumos(folio));
        using var registro = await cliente.PostAsync(Rutas.Consumos(folio), ApiCliente.CuerpoConsumo(new { tipo = Consumos.Medicamento }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(registro, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static async Task<JsonElement> ConsumosAsync(HttpClient cliente, string folio)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Consumos(folio));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.ConsumosCirugia);
    }
}
