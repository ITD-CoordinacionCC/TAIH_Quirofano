using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-22: el anestesiólogo pide a Farmacia los medicamentos de la cirugía.</summary>
public class MedicamentosControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string Propofol = "010.000.0242.00|200 mg|INTRAVENOSA|2";

    /// <summary>
    /// QX-22.1: Farmacia recibe el pedido según ENV-010, con las alergias validadas solo si la última
    /// verificación preoperatoria las confirmó con el resumen de Expediente, y Quirófano guarda el
    /// folio del despacho. Un 200 (pedido que Farmacia ya tenía) también cuenta como recibido.
    /// </summary>
    [Theory]
    [InlineData(MedicamentosPrueba.ConAlergiasValidadas, true, Propofol, " 010.000.4057.00 | 100 mcg | INTRAVENOSA |1")]
    [InlineData(MedicamentosPrueba.SinVerificacion, false, Propofol)]
    [InlineData(MedicamentosPrueba.AlergiasSinRevisar, false, Propofol)]
    [InlineData(MedicamentosPrueba.SinResumenClinico, false, Propofol)]
    [InlineData(MedicamentosPrueba.PedidoRepetido, false, ModulosFalsos.MedicamentoRepetido + "|1 g|ORAL|9999")]
    public async Task PedirMedicamentos_FarmaciaLoRecibe_GuardaElFolio(string folioCirugia, bool alergias, params string[] medicamentos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(Rutas.Medicamentos(folioCirugia), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, medicamentos));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var pedido = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.DespachoFarmacia);
        var referencia = pedido.GetProperty("folioReferencia").GetString()!;
        Assert.Matches(@"^QX-MED-2026-\d{6}$", referencia);
        Assert.Equal($"FAR-DSP-{referencia}", pedido.GetProperty("folioDespacho").GetString());
        Assert.Equal("PREPARANDO", pedido.GetProperty("estadoFarmacia").GetString());
        Assert.Equal(alergias, pedido.GetProperty("alergiasValidadasExpediente").GetBoolean());
        var enviado = ModulosFalsos.DespachosFarmacia[MedicamentosPrueba.Paciente(folioCirugia)];
        Assert.Equal(referencia, enviado.GetProperty("folioReferencia").GetString());
        Assert.Equal(MedicamentosPrueba.AnestesiologoUuid, enviado.GetProperty("personalUuid").GetString());
        Assert.Equal(MedicamentosPrueba.Sala, enviado.GetProperty("camaOSala").GetString());
        Assert.Equal(alergias, enviado.GetProperty("alergiasValidadasExpediente").GetBoolean());
        var esperados = medicamentos.Select(m => string.Join('|', m.Split('|').Select(p => p.Trim()))).ToList();
        Assert.Equal(esperados, enviado.GetProperty("partidas").EnumerateArray().Select(p =>
            $"{p.GetProperty("claveMedicamento").GetString()}|{p.GetProperty("dosis").GetString()}|{p.GetProperty("viaAdministracion").GetString()}|{p.GetProperty("cantidadSolicitada").GetInt32()}").ToList());
        var guardado = Assert.Single(await DespachosGuardados.ConsultarAsync(factory, folioCirugia));
        Assert.Equal($"FAR-DSP-{referencia}", guardado.FolioDespacho);
        Assert.Equal(alergias, guardado.AlergiasValidadas);
        Assert.Equal(esperados, guardado.Medicamentos);
    }

    /// <summary>
    /// QX-22.2: un pedido sin medicamentos, con cantidades no mayores a 0, con datos que faltan o de
    /// quien no es anestesiólogo del equipo se rechaza sin llamar a Farmacia y sin guardar nada.
    /// </summary>
    [Theory]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.PedidoSinMedicamentos)]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.CantidadMedicamentoInvalida, "010.000.0242.00|200 mg|INTRAVENOSA|0")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.CantidadMedicamentoInvalida, Propofol, "010.000.4057.00|100 mcg|INTRAVENOSA|-3")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.CantidadMedicamentoInvalida, "010.000.0242.00|200 mg|INTRAVENOSA|10000")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.CantidadMedicamentoInvalida, "010.000.0242.00|200 mg|INTRAVENOSA|")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.MedicamentoPedidoInvalido, " |200 mg|INTRAVENOSA|1")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.MedicamentoPedidoInvalido, "010.000.0242.00| |INTRAVENOSA|1")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.MedicamentoPedidoInvalido, "010.000.0242.00|200 mg|VIA-DE-MAS-DE-TREINTA-CARACTERES|1")]
    [InlineData(MedicamentosPrueba.AnestesiologoUuid, Mensajes.MedicamentoPedidoInvalido, "null")]
    [InlineData(null, Mensajes.FaltaAnestesiologoPedido, Propofol)]
    [InlineData(MedicamentosPrueba.CirujanoUuid, "no es anestesiólogo del equipo", Propofol)]
    public async Task PedirMedicamentos_Invalido_400(string? anestesiologo, string mensaje, params string[] medicamentos)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(Rutas.Medicamentos(MedicamentosPrueba.SinCambios), Cuerpo(anestesiologo, medicamentos));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.PedidoMedicamentosInvalido);
        Assert.Contains(mensaje, await respuesta.Content.ReadAsStringAsync());
        await AfirmarSinPedidoAsync(MedicamentosPrueba.SinCambios);
    }

    /// <summary>Una cirugía que no existe, o que ya terminó o se canceló, no admite pedidos.</summary>
    [Theory]
    [InlineData("QX-T-2299", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-T-folio-demasiado-largo-para-la-columna", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData(MedicamentosPrueba.Terminada, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData(MedicamentosPrueba.Cancelada, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    public async Task PedirMedicamentos_CirugiaQueNoLoAdmite_SeRechaza(string folioCirugia, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(Rutas.Medicamentos(folioCirugia), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, Propofol));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        await AfirmarSinPedidoAsync(folioCirugia);
    }

    /// <summary>QX-22.1: si Farmacia falla o contesta sin el folio, responde 503 y no se guarda.</summary>
    [Theory]
    [InlineData(ModulosFalsos.MedicamentoFarmaciaCaida)]
    [InlineData(ModulosFalsos.MedicamentoSinFolio)]
    [InlineData(ModulosFalsos.MedicamentoRespuestaIlegible)]
    [InlineData(ModulosFalsos.MedicamentoSinConexion)]
    [InlineData(ModulosFalsos.MedicamentoTiempoAgotado)]
    public async Task PedirMedicamentos_FarmaciaNoLoRecibe_503(string medicamento)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(
            Rutas.Medicamentos(MedicamentosPrueba.FarmaciaNoRecibe), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, $"{medicamento}|1 g|ORAL|1"));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.ServiceUnavailable, CodigosError.FarmaciaNoDisponible);
        Assert.Empty(await DespachosGuardados.ConsultarAsync(factory, MedicamentosPrueba.FarmaciaNoRecibe));
    }

    /// <summary>
    /// QX-22.1: si Farmacia rechaza los datos (400, 404 o 422), responde 400 con su detalle, o con uno
    /// propio si no lo manda, y no se guarda.
    /// </summary>
    [Theory]
    [InlineData(ModulosFalsos.MedicamentoRechazado400, "La dosis no es válida. Revisa la vía.")]
    [InlineData(ModulosFalsos.MedicamentoRechazado404, "El medicamento no existe.")]
    [InlineData(ModulosFalsos.MedicamentoRechazado422, Mensajes.FarmaciaRechazoPedido)]
    public async Task PedirMedicamentos_FarmaciaLoRechaza_400(string medicamento, string detalle)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Medicamentos);

        using var respuesta = await cliente.PostAsync(
            Rutas.Medicamentos(MedicamentosPrueba.FarmaciaNoRecibe), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, $"{medicamento}|1 g|ORAL|1"));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, CodigosError.PedidoRechazadoPorFarmacia);
        using var cuerpo = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(detalle, cuerpo.RootElement.GetProperty("errors")[0].GetProperty("detail").GetString());
        Assert.Empty(await DespachosGuardados.ConsultarAsync(factory, MedicamentosPrueba.FarmaciaNoRecibe));
    }

    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.SalasEnfermeria)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Medicamentos_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var respuesta = await cliente.PostAsync(
            Rutas.Medicamentos(MedicamentosPrueba.SinCambios), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, Propofol));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await AfirmarSinPedidoAsync(MedicamentosPrueba.SinCambios);
    }

    [Theory]
    [InlineData(MedicamentosPrueba.SinCambios)]
    public async Task Medicamentos_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var respuesta = await cliente.PostAsync(Rutas.Medicamentos(folioCirugia), Cuerpo(MedicamentosPrueba.AnestesiologoUuid, Propofol));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await AfirmarSinPedidoAsync(folioCirugia);
    }

    /// <summary>Cada medicamento como "clave|dosis|vía|cantidad"; "null" manda un elemento nulo.</summary>
    public static StringContent Cuerpo(string? anestesiologo, params string[] medicamentos) =>
        ApiCliente.Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.DespachoFarmacia,
                attributes = new
                {
                    anestesiologoUuid = anestesiologo,
                    medicamentos = medicamentos.Select(m => m == "null" ? null : Medicamento(m.Split('|'))).ToList(),
                },
            },
        }));

    private static object Medicamento(string[] partes) => new
    {
        claveMedicamento = partes[0],
        dosis = partes[1],
        viaAdministracion = partes[2],
        cantidad = partes[3].Length == 0 ? (int?)null : int.Parse(partes[3], System.Globalization.CultureInfo.InvariantCulture),
    };

    private async Task AfirmarSinPedidoAsync(string folioCirugia)
    {
        Assert.False(ModulosFalsos.DespachosFarmacia.ContainsKey(MedicamentosPrueba.Paciente(folioCirugia))
            && folioCirugia != MedicamentosPrueba.FarmaciaNoRecibe);
        Assert.Empty(await DespachosGuardados.ConsultarAsync(factory, folioCirugia));
    }
}
