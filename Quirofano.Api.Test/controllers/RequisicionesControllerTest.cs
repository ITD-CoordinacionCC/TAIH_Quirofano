using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-18: el jefe de quirófano pide a Almacén la reposición de material e instrumental.</summary>
public class RequisicionesControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-18.1: Almacén recibe la solicitud de insumos (moduloOrigen QX, el área de Quirófano,
    /// prioridad NORMAL y requeridaPara null) y el pedido queda guardado con su id, su folio y sus
    /// artículos.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001801", "ALM-GASA-10X10:200", "ALM-SET-LAPA-01:1")]
    [InlineData("0193a5b0-0000-7000-8000-000000001802", " ALM-EQ-ASPIRADOR :2")]
    public async Task PedirReposicion_AlmacenLaRecibe_SeGuarda(string solicitante, params string[] articulos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Requisicion);
        var guardado = Assert.Single(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
        var esperados = articulos.Select(a => string.Join(':', a.Split(':').Select(p => p.Trim()))).ToList();
        Assert.Equal(esperados, guardado.Articulos);
        Assert.Equal(guardado.Clave.ToString(), pedido.GetProperty("clave").GetString());
        Assert.Equal($"ALM-SOL-{guardado.BorradorId}", pedido.GetProperty("folioRequisicion").GetString());
        Assert.Equal(TokenSeguridad.Personal(CuentasPrueba.RequisicionJefe), pedido.GetProperty("responsable").GetString());
        Assert.Equal(guardado.BorradorId, guardado.IdAlmacen);
        Assert.Equal($"ALM-SOL-{guardado.BorradorId}", guardado.Folio);
        using var enviada = JsonDocument.Parse(Assert.Single(ModulosFalsos.SolicitudesAlmacen[guardado.BorradorId]));
        Assert.Equal(esperados, Partidas(enviada.RootElement.GetProperty("partidas")));
    }

    /// <summary>
    /// QX-18.1: si la respuesta de Almacén se pierde, el pedido queda pendiente; al mandarlo otra vez
    /// va con el mismo borradorId y el mismo cuerpo, Almacén contesta 200 y queda con su folio.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001861", "ALM-T-PERDIDA:3", "ALM-GASA-10X10:2")]
    public async Task PedirReposicion_Reintento_MismoBorrador(string solicitante, params string[] articulos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);
        using var primera = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));
        await ErroresEsperados.AfirmarAsync(primera, HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible);
        var pendiente = Assert.Single(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
        Assert.Null(pendiente.Folio);

        using var segunda = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));

        Assert.Equal(HttpStatusCode.Created, segunda.StatusCode);
        var guardado = Assert.Single(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
        Assert.Equal(pendiente.BorradorId, guardado.BorradorId);
        Assert.Equal($"ALM-SOL-{guardado.BorradorId}", guardado.Folio);
        var enviadas = ModulosFalsos.SolicitudesAlmacen[guardado.BorradorId];
        Assert.Equal(2, enviadas.Count);
        Assert.Equal(enviadas[0], enviadas[1]);
    }

    /// <summary>
    /// QX-18.1: cada pedido nuevo lleva su borradorId: repetir uno que Almacén ya confirmó, o mandar
    /// otras cantidades mientras hay uno pendiente, no reutiliza el anterior.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001871", "ALM-GASA-10X10:3", "ALM-GASA-10X10:3")]
    [InlineData("0193a5b0-0000-7000-8000-000000001872", "ALM-T-PERDIDA:3", "ALM-T-PERDIDA:4")]
    public async Task PedirReposicion_OtroPedido_OtroBorrador(string solicitante, string primero, string segundo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var primera = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, primero));
        using var segunda = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, segundo));

        var guardados = await RequisicionesGuardadas.ConsultarAsync(factory, solicitante);
        Assert.Equal(2, guardados.Select(g => g.BorradorId).Distinct().Count());
    }

    /// <summary>
    /// QX-18.2: un pedido sin artículos, con cantidades no mayores a 0 o con datos que faltan se
    /// rechaza sin llamar a Almacén y sin guardar nada.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001811", Mensajes.RequisicionSinArticulos)]
    [InlineData("0193a5b0-0000-7000-8000-000000001812", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:0")]
    [InlineData("0193a5b0-0000-7000-8000-000000001813", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:-5", "ALM-SET-LAPA-01:1")]
    [InlineData("0193a5b0-0000-7000-8000-000000001814", Mensajes.CantidadRequisicionInvalida, "ALM-GASA-10X10:10000")]
    [InlineData("0193a5b0-0000-7000-8000-000000001815", Mensajes.ArticuloRequisicionInvalido, " :3")]
    [InlineData("0193a5b0-0000-7000-8000-000000001816", Mensajes.ArticuloRequisicionRepetido, "ALM-GASA-10X10:3", "ALM-GASA-10X10 :4")]
    [InlineData("00000000-0000-0000-0000-000000000000", Mensajes.FaltaSolicitanteRequisicion, "ALM-GASA-10X10:3")]
    public async Task PedirReposicion_Invalido_400(string solicitante, string mensaje, params string[] articulos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, articulos));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.RequisicionInvalida);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        Assert.Empty(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
    }

    /// <summary>
    /// QX-18.1: si Almacén rechaza los datos (400, 404 o 422, como con un artículo que no existe) es
    /// 400 con su detalle, o uno genérico; el pedido queda marcado como rechazado y, al mandarlo
    /// otra vez, va con otro borradorId.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001821", ModulosFalsos.ArticuloNoExiste, "Un artículo no existe.")]
    [InlineData("0193a5b0-0000-7000-8000-000000001831", ModulosFalsos.ArticuloRechazo400, "La cantidad no es válida.")]
    [InlineData("0193a5b0-0000-7000-8000-000000001832", ModulosFalsos.ArticuloRechazo404, Mensajes.AlmacenRechazoRequisicion)]
    [InlineData("0193a5b0-0000-7000-8000-000000001833", ModulosFalsos.ArticuloRechazoIlegible, Mensajes.AlmacenRechazoRequisicion)]
    public async Task PedirReposicion_AlmacenLaRechaza_400(string solicitante, string articulo, string detalle)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var primera = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, $"{articulo}:1"));
        using var segunda = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, $"{articulo}:1"));

        await ErroresEsperados.AfirmarAsync(primera, HttpStatusCode.BadRequest, CodigosError.PedidoRechazadoPorAlmacen);
        using var error = JsonDocument.Parse(await primera.Content.ReadAsStringAsync());
        Assert.Equal(detalle, error.RootElement.GetProperty("errors")[0].GetProperty("detail").GetString());
        var guardados = await RequisicionesGuardadas.ConsultarAsync(factory, solicitante);
        Assert.Equal(2, guardados.Select(g => g.BorradorId).Distinct().Count());
        Assert.All(guardados, g => Assert.True(g.Rechazada && g.Folio is null));
    }

    /// <summary>
    /// QX-18.1: con 401, 403, 409, 5xx, sin contestar a tiempo o con una respuesta sin id, sin folio o
    /// ilegible, es 503 y el pedido queda pendiente, sin folio.
    /// </summary>
    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001822", ModulosFalsos.ArticuloAlmacenCaido)]
    [InlineData("0193a5b0-0000-7000-8000-000000001823", ModulosFalsos.ArticuloBorradorEnConflicto)]
    [InlineData("0193a5b0-0000-7000-8000-000000001824", ModulosFalsos.ArticuloSinFolio)]
    [InlineData("0193a5b0-0000-7000-8000-000000001825", ModulosFalsos.ArticuloRespuestaIlegible)]
    [InlineData("0193a5b0-0000-7000-8000-000000001826", ModulosFalsos.ArticuloSinToken)]
    [InlineData("0193a5b0-0000-7000-8000-000000001827", ModulosFalsos.ArticuloProhibido)]
    [InlineData("0193a5b0-0000-7000-8000-000000001828", ModulosFalsos.ArticuloSinTiempo)]
    public async Task PedirReposicion_AlmacenNoLaConfirma_QuedaPendiente(string solicitante, string articulo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.RequisicionJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, $"{articulo}:1"));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible);
        var pendiente = Assert.Single(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
        Assert.Null(pendiente.Folio);
        Assert.Null(pendiente.IdAlmacen);
        Assert.False(pendiente.Rechazada);
        Assert.Single(ModulosFalsos.SolicitudesAlmacen[pendiente.BorradorId]);
    }

    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.BitacoraLimpieza)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Requisiciones_RolSinPermiso_403(string cuenta)
    {
        const string solicitante = "0193a5b0-0000-7000-8000-000000001831";
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var pedido = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, "ALM-GASA-10X10:1"));

        await ErroresEsperados.AfirmarAsync(pedido, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.Empty(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
    }

    [Theory]
    [InlineData("0193a5b0-0000-7000-8000-000000001841")]
    public async Task Requisiciones_SinToken_401(string solicitante)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.PostAsync(Rutas.Requisiciones, Cuerpo(solicitante, "ALM-GASA-10X10:1"));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        Assert.Empty(await RequisicionesGuardadas.ConsultarAsync(factory, solicitante));
    }

    /// <summary>Cada artículo como "clave:cantidad".</summary>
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
                    }).ToList(),
                },
            },
        }));

    private static List<string> Partidas(JsonElement partidas) =>
        partidas.EnumerateArray()
            .Select(p => $"{p.GetProperty("clave").GetString()}:{p.GetProperty("cantidad").GetInt32()}")
            .ToList();
}
