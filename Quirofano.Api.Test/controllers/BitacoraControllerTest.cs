using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-15: bitácora de acciones del quirófano.</summary>
public class BitacoraControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-15.1: limpieza, enfermería y el jefe registran su acción con responsable, fecha y hora, y
    /// queda en el reporte del día; la sala o el equipo cambian de estado. Con varios roles basta que
    /// uno registre la acción, venga en el orden que venga.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaLimpieza, null, null, EstadosSala.EnLimpieza)]
    [InlineData(CuentasPrueba.BitacoraEnfermeria, Bitacora.Esterilizacion, null, "ALM-SET-LAPA-01", null, null)]
    [InlineData(CuentasPrueba.BitacoraJefe, Bitacora.MantenimientoEquipo, null, "ALM-EQ-MESA", BitacoraPrueba.InventarioNuevo, EstadosEquipo.EnMantenimiento)]
    [InlineData(CuentasPrueba.BitacoraApoyoLimpieza, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaLimpieza, null, null, EstadosSala.EnLimpieza)]
    [InlineData(CuentasPrueba.BitacoraLimpiezaApoyo, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaLimpieza, null, null, EstadosSala.EnLimpieza)]
    public async Task RegistrarAccion_GuardaConResponsable(
        string cuenta, string tipo, string? claveSala, string? claveArticulo, string? inventario, string? estado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, Cuerpo(tipo, claveSala, claveArticulo, inventario, " Turno matutino "));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var accion = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.AccionBitacora);
        Assert.Equal(TokenSeguridad.Personal(cuenta), accion.GetProperty("responsable").GetString());
        Assert.Equal(estado, accion.GetProperty("estadoResultante").GetString());
        Assert.Equal("Turno matutino", accion.GetProperty("observaciones").GetString());
        var registrada = accion.GetProperty("registradaEn").GetDateTime();
        var reporte = await ReporteAsync(cliente, $"fecha={registrada:yyyy-MM-dd}&equipo={inventario ?? claveArticulo}&claveSala={claveSala}");
        var guardada = Assert.Single(reporte, a => a.GetProperty("clave").GetString() == accion.GetProperty("clave").GetString());
        Assert.Equal(tipo, guardada.GetProperty("tipo").GetString());
        Assert.Equal(claveSala, guardada.GetProperty("claveSala").GetString());
        Assert.Equal(inventario, guardada.GetProperty("numeroInventario").GetString());
        Assert.Equal(TokenSeguridad.Personal(cuenta), guardada.GetProperty("responsable").GetString());
        if (claveSala is not null)
        {
            Assert.EndsWith($"|{estado}", (await ApiCliente.ConsultarSalasAsync(cliente))[claveSala]);
        }
    }

    /// <summary>
    /// QX-15.2: el artículo se valida con Almacén: si no existe, 404; si no es del tipo que pide la
    /// acción, 400; si Almacén no responde, 503. En ningún caso se guarda.
    /// </summary>
    [Theory]
    [InlineData(Bitacora.Esterilizacion, ModulosFalsos.ArticuloNoExiste, null, HttpStatusCode.NotFound, CodigosError.ArticuloNoEncontrado)]
    [InlineData(Bitacora.Esterilizacion, "ALM-EQ-ASPIRADOR", null, HttpStatusCode.BadRequest, CodigosError.ArticuloTipoInvalido)]
    [InlineData(Bitacora.FallaEquipo, "ALM-GASA-10X10", "INV-ALM-900003", HttpStatusCode.BadRequest, CodigosError.ArticuloTipoInvalido)]
    [InlineData(Bitacora.FallaEquipo, ModulosFalsos.ArticuloAlmacenCaido, "INV-ALM-900004", HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible)]
    [InlineData(Bitacora.Esterilizacion, ModulosFalsos.ArticuloSinTipo, null, HttpStatusCode.ServiceUnavailable, CodigosError.AlmacenNoDisponible)]
    public async Task RegistrarAccion_ValidaArticuloConAlmacen(
        string tipo, string claveArticulo, string? inventario, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, Cuerpo(tipo, null, claveArticulo, inventario, null));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.Empty(await ReporteAsync(cliente, $"equipo={claveArticulo}"));
    }

    /// <summary>
    /// QX-15.3: una acción con un tipo que no existe o sin los datos que pide se rechaza; también
    /// la que el rol no registra (403) y la de una sala que no existe (404). Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.BitacoraJefe, "BARRIDO", BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraJefe, null, BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.LimpiezaRutina, " ", null, null, null, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraEnfermeria, Bitacora.Esterilizacion, BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraJefe, Bitacora.MantenimientoEquipo, BitacoraPrueba.SalaRechazos, "ALM-EQ-MESA", "INV-900001", null, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaRechazos, null, null, 201, HttpStatusCode.BadRequest, CodigosError.AccionBitacoraInvalida)]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.Esterilizacion, BitacoraPrueba.SalaRechazos, "ALM-SET-ORTO-01", null, null, HttpStatusCode.Forbidden, CodigosError.SinPermiso)]
    [InlineData(CuentasPrueba.BitacoraEnfermeria, Bitacora.FallaEquipo, BitacoraPrueba.SalaRechazos, "ALM-EQ-MESA", "INV-ALM-900005", null, HttpStatusCode.Forbidden, CodigosError.SinPermiso)]
    [InlineData(CuentasPrueba.Cirujano, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.Forbidden, CodigosError.SinPermiso)]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.LimpiezaRutina, "SALA-T99", null, null, null, HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada)]
    [InlineData(CuentasPrueba.BitacoraLimpieza, Bitacora.LimpiezaAFondo, BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.Conflict, CodigosError.EstadoSalaNoPermiteAccion)]
    [InlineData(CuentasPrueba.BitacoraApoyoCirujano, Bitacora.LimpiezaRutina, BitacoraPrueba.SalaRechazos, null, null, null, HttpStatusCode.Forbidden, CodigosError.SinPermiso)]
    [InlineData(CuentasPrueba.BitacoraEnfermeriaLimpieza, Bitacora.FallaEquipo, BitacoraPrueba.SalaRechazos, "ALM-EQ-MESA", "INV-ALM-900005", null, HttpStatusCode.Forbidden, CodigosError.SinPermiso)]
    public async Task RegistrarAccion_Invalida_NoGuarda(
        string cuenta, string? tipo, string? claveSala, string? claveArticulo, string? inventario, int? largoObservaciones,
        HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var observaciones = largoObservaciones is { } largo ? new string('x', largo) : null;

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, Cuerpo(tipo, claveSala, claveArticulo, inventario, observaciones));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraJefe);
        Assert.Empty(await ReporteAsync(jefe, $"claveSala={BitacoraPrueba.SalaRechazos}"));
        Assert.Empty(await ReporteAsync(jefe, "equipo=INV-ALM-900005"));
        Assert.EndsWith($"|{EstadosSala.FueraDeServicio}", (await ApiCliente.ConsultarSalasAsync(jefe))[BitacoraPrueba.SalaRechazos]);
    }

    /// <summary>
    /// QX-15.4: la limpieza deja la sala en limpieza y su fin, disponible; la falla deja el equipo
    /// fuera de servicio, el mantenimiento en mantenimiento y su fin, disponible. Un estado que no
    /// admite la acción (409) o una pieza de otro artículo (400) se rechazan y no se guardan. Cada
    /// paso es "status tipo artículo estado-o-código", con "-" si no lleva artículo.
    /// </summary>
    [Theory]
    [InlineData(BitacoraPrueba.SalaCiclo, null,
        "201 LIMPIEZA_A_FONDO - EN_LIMPIEZA", "201 FIN_LIMPIEZA - DISPONIBLE", "409 FIN_LIMPIEZA - ESTADO_SALA_NO_PERMITE_ACCION")]
    [InlineData(null, BitacoraPrueba.InventarioCiclo,
        "201 FALLA_EQUIPO ALM-EQ-MONITOR FUERA_DE_SERVICIO", "201 MANTENIMIENTO_EQUIPO ALM-EQ-MONITOR EN_MANTENIMIENTO",
        "201 FIN_MANTENIMIENTO ALM-EQ-MONITOR DISPONIBLE", "409 FIN_MANTENIMIENTO ALM-EQ-MONITOR ESTADO_EQUIPO_NO_PERMITE_ACCION",
        "400 FALLA_EQUIPO ALM-EQ-LAMPARA ACCION_BITACORA_INVALIDA")]
    public async Task RegistrarAccion_CambiaEstadoDeSalaOEquipo(string? claveSala, string? inventario, params string[] pasos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraJefe);

        foreach (var partes in pasos.Select(p => p.Split(' ')))
        {
            var status = (HttpStatusCode)int.Parse(partes[0], System.Globalization.CultureInfo.InvariantCulture);
            var articulo = partes[2] == "-" ? null : partes[2];
            using var respuesta = await cliente.PostAsync(Rutas.Bitacora, Cuerpo(partes[1], claveSala, articulo, inventario, null));

            if (status == HttpStatusCode.Created)
            {
                var accion = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.AccionBitacora);
                Assert.Equal(partes[3], accion.GetProperty("estadoResultante").GetString());
                continue;
            }

            await ErroresEsperados.AfirmarAsync(respuesta, status, partes[3]);
        }

        var acciones = await ReporteAsync(cliente, $"equipo={inventario}&claveSala={claveSala}");
        Assert.Equal(pasos.Count(p => p.StartsWith("201", StringComparison.Ordinal)), acciones.Count);
    }

    /// <summary>QX-15.5: no se registra la limpieza de una sala en uso, y la sala sigue en uso.</summary>
    [Theory]
    [InlineData(Bitacora.LimpiezaRutina)]
    [InlineData(Bitacora.LimpiezaAFondo)]
    public async Task RegistrarLimpieza_SalaEnUso_409(string tipo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraLimpieza);

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, Cuerpo(tipo, BitacoraPrueba.SalaEnUso, null, null, null));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.SalaEnUso);
        Assert.Empty(await ReporteAsync(cliente, $"claveSala={BitacoraPrueba.SalaEnUso}"));
        Assert.EndsWith($"|{EstadosSala.EnUso}", (await ApiCliente.ConsultarSalasAsync(cliente))[BitacoraPrueba.SalaEnUso]);
    }

    /// <summary>QX-15.6: el reporte de un día, en orden, por sala, equipo (inventario o clave del artículo) o tipo de acción.</summary>
    [Theory]
    [InlineData("", "LIMPIEZA_RUTINA,ESTERILIZACION,FIN_LIMPIEZA,MANTENIMIENTO_EQUIPO,FIN_MANTENIMIENTO")]
    [InlineData("&claveSala=" + BitacoraPrueba.SalaReporte, "LIMPIEZA_RUTINA,FIN_LIMPIEZA")]
    [InlineData("&equipo=" + BitacoraPrueba.InventarioReporte, "MANTENIMIENTO_EQUIPO,FIN_MANTENIMIENTO")]
    [InlineData("&equipo=ALM-SET-ORTO-01", "ESTERILIZACION")]
    [InlineData("&tipo=" + Bitacora.FinLimpieza, "FIN_LIMPIEZA")]
    [InlineData("&claveSala=" + BitacoraPrueba.SalaReporte + "&tipo=" + Bitacora.Esterilizacion, "")]
    public async Task ConsultarBitacora_PorFechaSalaEquipoOTipo(string filtros, string tipos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Cirujano);

        var acciones = await ReporteAsync(cliente, $"fecha={BitacoraPrueba.FechaReporte}{filtros}");

        Assert.Equal(tipos, string.Join(',', acciones.Select(a => a.GetProperty("tipo").GetString())));
    }

    /// <summary>QX-15.6: sin fecha, el reporte es de hoy (2026-12-10 en el reloj de las pruebas); los filtros no válidos se rechazan.</summary>
    [Theory]
    [InlineData("", HttpStatusCode.OK, "2026-12-10")]
    [InlineData("?fecha=15-11-2026", HttpStatusCode.BadRequest, CodigosError.FechaInvalida)]
    [InlineData("?claveSala=SALA-DEMASIADO-LARGA", HttpStatusCode.BadRequest, CodigosError.FiltroBitacoraInvalido)]
    [InlineData("?equipo=ALM-UNA-CLAVE-DE-MAS-DE-TREINTA-CARACTERES", HttpStatusCode.BadRequest, CodigosError.FiltroBitacoraInvalido)]
    [InlineData("?tipo=BARRIDO", HttpStatusCode.BadRequest, CodigosError.FiltroBitacoraInvalido)]
    public async Task ConsultarBitacora_SinFechaOFiltroInvalido(string consulta, HttpStatusCode status, string esperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraLimpieza);

        using var respuesta = await cliente.GetAsync(Rutas.Bitacora + consulta);

        if (status != HttpStatusCode.OK)
        {
            await ErroresEsperados.AfirmarAsync(respuesta, status, esperado);
            return;
        }

        Assert.Equal(esperado, (await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Bitacora)).GetProperty("fecha").GetString());
    }

    [Theory]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Bitacora_CuentaDeServicio_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.GetAsync(Rutas.Bitacora);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Bitacora_SinToken_401(string metodo)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.SendAsync(new HttpRequestMessage(new HttpMethod(metodo), Rutas.Bitacora)
        {
            Content = Cuerpo(Bitacora.LimpiezaRutina, BitacoraPrueba.SalaRechazos, null, null, null),
        });

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    private static StringContent Cuerpo(string? tipo, string? claveSala, string? claveArticulo, string? inventario, string? observaciones) =>
        ApiCliente.Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.AccionBitacora,
                attributes = new { tipo, claveSala, claveArticulo, numeroInventario = inventario, observaciones },
            },
        }));

    private static async Task<List<JsonElement>> ReporteAsync(HttpClient cliente, string consulta)
    {
        using var respuesta = await cliente.GetAsync($"{Rutas.Bitacora}?{consulta}");
        var bitacora = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Bitacora);
        return bitacora.GetProperty("acciones").EnumerateArray().ToList();
    }
}
