using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-18: el jefe de quirófano pide a Almacén la reposición de material e instrumental.</summary>
public class RequisicionesControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-18.1: Almacén recibe la requisición según ENV-011 (moduloOrigen QX, folioReferencia null)
    /// y el pedido queda guardado con su folio y sus artículos.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001801", "ALM-GASA-10X10:200:PIEZA", "ALM-SET-LAPA-01:1:SET")]
    [InlineData("0193a5b0-0000-7000-8000-000000001802", " ALM-EQ-ASPIRADOR :2: PIEZA ")]
    public async Task PedirReposicion_AlmacenLaRecibe_SeGuarda(string solicitante, params string[] articulos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Requisicion);
        var clave = pedido.GetProperty("clave").GetString();
        Assert.Equal($"ALM-REQ-{clave}", pedido.GetProperty("folioRequisicion").GetString());
        Assert.Equal("RECIBIDA", pedido.GetProperty("estadoAlmacen").GetString());
        Assert.Equal(CuentasPrueba.RequisicionJefe, pedido.GetProperty("responsable").GetString());
        var enviada = ModulosFalsos.RequisicionesAlmacen[solicitante];
        Assert.Equal(clave, enviada.GetProperty("claveOrigen").GetString());
        Assert.Equal(JsonValueKind.Null, enviada.GetProperty("folioReferencia").ValueKind);
        var esperados = articulos.Select(a => string.Join(':', a.Split(':').Select(p => p.Trim()))).ToList();
        Assert.Equal(esperados, Articulos(enviada.GetProperty("articulos")));
        var guardado = Assert.Single(await GuardadosAsync(factory, solicitante));
        Assert.Equal(clave, guardado.GetProperty("clave").GetString());
        Assert.Equal(esperados, Articulos(guardado.GetProperty("articulos")));
    }

    /// <summary>
    /// QX-18.2: un pedido sin artículos, con cantidades no mayores a 0 o con datos que faltan se
    /// rechaza sin llamar a Almacén y sin guardar nada.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001811", Mensajes.RequisicionSinArticulos)]
    [InlineData("0193a5b0-0000-7000-8000-000000001812", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:0:PIEZA")]
    [InlineData("0193a5b0-0000-7000-8000-000000001813", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:-5:PIEZA", "ALM-SET-LAPA-01:1:SET")]
    [InlineData("0193a5b0-0000-7000-8000-000000001814", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:10000:PIEZA")]
    [InlineData("0193a5b0-0000-7000-8000-000000001815", Mensajes.ArticuloRequisicionInvalido, "ALM-GASA-10X10:3: ")]
    [InlineData("0193a5b0-0000-7000-8000-000000001816", Mensajes.ArticuloRequisicionRepetido, "ALM-GASA-10X10:3:PIEZA", "ALM-GASA-10X10 :4:PIEZA")]
    [InlineData("00000000-0000-0000-0000-000000000000", Mensajes.FaltaSolicitanteRequisicion, "ALM-GASA-10X10:3:PIEZA")]
    public async Task PedirReposicion_Invalido_400(string solicitante, string mensaje, params string[] articulos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.RequisicionInvalida);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        Assert.False(ModulosFalsos.RequisicionesAlmacen.ContainsKey(solicitante));
        Assert.Empty(await GuardadosAsync(factory, solicitante));
    }

    /// <summary>QX-18.1: si Almacén no tiene un artículo (404) o no recibe el pedido (503), no se guarda.</summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001821", ModulosFalsos.ArticuloNoExiste, HttpStatusCode.NotFound, CodigosError.ArticuloNoEncontrado)]
    [InlineData("0193a5b0-0000-7000-8000-000000001822", ModulosFalsos.ArticuloAlmacenCaido, HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible)]
    public async Task PedirReposicion_AlmacenNoLaRecibe_NoSeGuarda(string solicitante, string articulo, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, "ALM-GASA-10X10:3:PIEZA", $"{articulo}:1:PIEZA"));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.True(ModulosFalsos.RequisicionesAlmacen.ContainsKey(solicitante));
        Assert.Empty(await GuardadosAsync(factory, solicitante));
    }

    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.BitacoraLimpieza)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Requisiciones_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var consulta = await cliente.GetAsync(Rutas.Requisiciones);
        using var pedido = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo("0193a5b0-0000-7000-8000-000000001831", "ALM-GASA-10X10:1:PIEZA"));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.False(ModulosFalsos.RequisicionesAlmacen.ContainsKey("0193a5b0-0000-7000-8000-000000001831"));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Requisiciones_SinToken_401(string metodo)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), Rutas.Requisiciones)
        {
            Content = Cuerpo("0193a5b0-0000-7000-8000-000000001841", "ALM-GASA-10X10:1:PIEZA"),
        });

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>Cada artículo como "clave:cantidad:unidad".</summary>
    public static StringContent Cuerpo(string solicitante, params string[] articulos) =>
        ApiCliente.Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.Requisicion,
                attributes = new
                {
                    solicitanteUuid = solicitante,
                    articulos = articulos.Select(a => a.Split(':')).Select(p => new
                    {
                        claveArticulo = p[0],
                        cantidad = int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture),
                        unidad = p[2],
                    }).ToList(),
                },
            },
        }));

    /// <summary>Los pedidos guardados de ese solicitante, como los ve el jefe.</summary>
    public static async Task<List<JsonElement>> GuardadosAsync(WebApplicationFactory<Program> factory, string solicitante)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);
        using var respuesta = await jefe.GetAsync(Rutas.Requisiciones);
        var pedidos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Requisiciones);
        return pedidos.EnumerateArray().Where(p => p.GetProperty("solicitanteUuid").GetString() == solicitante).ToList();
    }

    private static List<string> Articulos(JsonElement articulos) =>
        articulos.EnumerateArray()
            .Select(a => $"{a.GetProperty("claveArticulo").GetString()}:{a.GetProperty("cantidad").GetInt32()}:{a.GetProperty("unidad").GetString()}")
            .ToList();
}
