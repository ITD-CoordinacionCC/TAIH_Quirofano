using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-11: pedir sangre urgente durante la cirugía. Una prueba por caso de uso, por los controllers.</summary>
public class SangreControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-11.1: el anestesiólogo pide sangre urgente sobre la reserva; Banco de Sangre recibe el
    /// adicional en la ruta del folio de la reserva (ENV-008) y cada pedido queda con su propio folio.
    /// </summary>
    [Theory]
    [InlineData(SangrePrueba.EnCurso, "PLAQUETAS", 2, 1)]
    [InlineData(SangrePrueba.DosPedidos, "ERITROCITOS", 20, 2)]
    public async Task PedirSangre_DuranteLaCirugia_LlegaABancoDeSangre(string folio, string componente, int unidades, int pedidos)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Sangre);

        HttpResponseMessage? ultima = null;
        for (var i = 0; i < pedidos; i++)
        {
            ultima?.Dispose();
            ultima = await anestesia.PostAsync(Rutas.SangreAdicional(folio), ApiCliente.CuerpoSangre(new { componente, unidades }));
            Assert.Equal(HttpStatusCode.Created, ultima.StatusCode);
        }

        var pedido = await ApiCliente.AtributosAsync(ultima!, TiposRespuesta.PedidoSangre);
        ultima!.Dispose();
        var enBanco = ModulosFalsos.PedidosAdicionales[SangrePrueba.FolioReserva(folio)];
        Assert.Equal(pedidos, enBanco.Count);
        Assert.Equal(componente, enBanco[^1].GetProperty("componente").GetString());
        Assert.Equal(unidades, enBanco[^1].GetProperty("cantidad").GetInt32());
        Assert.Equal(SangreTransoperatoria.Prioridad, enBanco[^1].GetProperty("prioridad").GetString());
        Assert.Equal("SOL-ADIC-" + enBanco[^1].GetProperty("uidSolicitudOrigen").GetString(), pedido.GetProperty("folioBancoSangre").GetString());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.Sangre), pedido.GetProperty("responsable").GetString());
        Assert.Equal("2026-12-10T02:00:00", pedido.GetProperty("solicitadoEn").GetString());
        var consulta = await SangreAsync(anestesia, folio);
        Assert.True(consulta.GetProperty("tieneReserva").GetBoolean());
        var guardados = consulta.GetProperty("pedidos").EnumerateArray().ToList();
        Assert.Equal(pedidos, guardados.Count);
        Assert.Equal(pedidos, guardados.Select(g => g.GetProperty("folioBancoSangre").GetString()).Distinct().Count());
    }

    /// <summary>
    /// QX-11.2: sin unidades, con unidades no mayores a 0 o de más, o con un componente que no
    /// existe, se rechaza. Tampoco se pide si la cirugía no ha empezado, no tiene reserva o no existe;
    /// si Banco de Sangre no responde, 503. Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData(SangrePrueba.SinCambios, "PLAQUETAS", null, HttpStatusCode.BadRequest, CodigosError.UnidadesSangreInvalidas)]
    [InlineData(SangrePrueba.SinCambios, "PLAQUETAS", 0, HttpStatusCode.BadRequest, CodigosError.UnidadesSangreInvalidas)]
    [InlineData(SangrePrueba.SinCambios, "PLAQUETAS", -2, HttpStatusCode.BadRequest, CodigosError.UnidadesSangreInvalidas)]
    [InlineData(SangrePrueba.SinCambios, "PLAQUETAS", 21, HttpStatusCode.BadRequest, CodigosError.UnidadesSangreInvalidas)]
    [InlineData(SangrePrueba.SinCambios, "SANGRE_TOTAL", 1, HttpStatusCode.BadRequest, CodigosError.ComponenteSangreInvalido)]
    [InlineData(SangrePrueba.SinCambios, null, 1, HttpStatusCode.BadRequest, CodigosError.ComponenteSangreInvalido)]
    [InlineData(SangrePrueba.Programada, "PLAQUETAS", 1, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData(SangrePrueba.SinReserva, "PLAQUETAS", 1, HttpStatusCode.Conflict, CodigosError.SangreSinReserva)]
    [InlineData(SangrePrueba.BancoCaido, "PLAQUETAS", 1, HttpStatusCode.ServiceUnavailable, CodigosError.BancoSangreNoDisponible)]
    [InlineData("QX-T-9999", "PLAQUETAS", 1, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", "PLAQUETAS", 1, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task PedirSangre_Invalido_NoSeGuarda(string folio, string? componente, int? unidades, HttpStatusCode status, string codigoError)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Sangre);

        using var respuesta = await anestesia.PostAsync(Rutas.SangreAdicional(folio), ApiCliente.CuerpoSangre(new { componente, unidades }));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.False(ModulosFalsos.PedidosAdicionales.ContainsKey(SangrePrueba.FolioReserva(folio)));
        Assert.True(status != HttpStatusCode.ServiceUnavailable || ModulosFalsos.PedidosAdicionales.ContainsKey(ModulosFalsos.FolioSangreCaido));
        using var consulta = await anestesia.GetAsync(Rutas.Sangre(folio));
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
            return;
        }

        var sangre = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.SangreCirugia);
        Assert.Equal(0, sangre.GetProperty("pedidos").GetArrayLength());
        Assert.Equal(folio != SangrePrueba.SinReserva, sangre.GetProperty("tieneReserva").GetBoolean());
    }

    /// <summary>Solo el anestesiólogo pide sangre durante la cirugía (equipo.md, "Roles").</summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Sangre_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var folio = SangrePrueba.SinCambios;

        using var consulta = await cliente.GetAsync(Rutas.Sangre(folio));
        using var pedido = await cliente.PostAsync(Rutas.SangreAdicional(folio), ApiCliente.CuerpoSangre(new { componente = "PLAQUETAS", unidades = 1 }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData(SangrePrueba.SinCambios)]
    public async Task Sangre_SinToken_401(string folio)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Sangre(folio));
        using var pedido = await cliente.PostAsync(Rutas.SangreAdicional(folio), ApiCliente.CuerpoSangre(new { componente = "PLAQUETAS", unidades = 1 }));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static async Task<JsonElement> SangreAsync(HttpClient cliente, string folio)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Sangre(folio));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.SangreCirugia);
    }
}
