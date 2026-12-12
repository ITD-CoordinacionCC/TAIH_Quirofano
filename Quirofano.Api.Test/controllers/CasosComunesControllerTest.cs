using System.Net;
using System.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-C: los casos comunes a todo el módulo. Ningún rechazo guarda ni cambia nada.</summary>
public class CasosComunesControllerTest(QuirofanoApiCasosComunesFactory factory) : IClassFixture<QuirofanoApiCasosComunesFactory>
{
    private const string SinCirugia = "QX-T-2999";
    private const string SinSala = "SALA-NADA";

    /// <summary>QX-C.1: si la cirugía o la sala que se pide no existe, 404 y se dice cuál falta.</summary>
    [Theory]
    [InlineData("ver-programacion", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("reprogramar", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("suspender", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("cancelar", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-equipo", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("asignar-integrante", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-verificacion", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("asignar-encargado", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("verificar", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-cirugia-segura", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-fase", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-conteo", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("terminar", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-anestesia", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-anestesia", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-consumos", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-consumo", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-nota", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-nota", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-entrega", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("entregar", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-sangre", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("pedir-sangre", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("ver-estudios", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("confirmar-estudio", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("pedir-imagen", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("pedir-medicamentos", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("registrar-incidencia", SinCirugia, CodigosError.CirugiaNoEncontrada)]
    [InlineData("cambiar-estado-sala", SinSala, CodigosError.SalaNoEncontrada)]
    [InlineData("consultar-acceso-sala", SinSala, CodigosError.SalaNoEncontrada)]
    [InlineData("programar-en-sala", SinSala, CodigosError.SalaNoEncontrada)]
    [InlineData("reprogramar-en-sala", SinSala, CodigosError.SalaNoEncontrada)]
    public async Task SalaOCirugia_QueNoExiste_404(string nombre, string recurso, string codigoError)
    {
        var accion = Acciones.Todas[nombre];
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, accion.Cuenta);
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);

        using var respuesta = await accion.EnviarAsync(cliente, recurso);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.NotFound, codigoError);
        Assert.Contains(recurso, await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>QX-C.2: sin token, con uno vencido, que todavía no vale, de otra llave o ilegible: 401. Una fila por controller.</summary>
    [Theory]
    [InlineData("GET", "/api/interna/bitacora")]
    [InlineData("GET", "/api/interna/programa")]
    [InlineData("GET", "/api/interna/salas")]
    [InlineData("GET", "/api/interna/solicitudes-cirugia")]
    [InlineData("POST", "/api/interna/requisiciones")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/anestesia")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/cirugia-segura")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/consumos")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/entrega")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/equipo")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/estudios-imagen")]
    [InlineData("POST", "/api/interna/cirugias/QX-T-2906/incidencias")]
    [InlineData("POST", "/api/interna/cirugias/QX-T-2906/medicamentos")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/nota-postoperatoria")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/programacion")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/sangre")]
    [InlineData("GET", "/api/interna/cirugias/QX-T-2906/verificacion")]
    [InlineData("GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData("GET", "/api/externa/v1/cirugias")]
    [InlineData("GET", "/api/externa/v1/procedimientos")]
    [InlineData("POST", "/api/externa/v1/solicitudes-cirugia")]
    public async Task Peticion_SinTokenValido_401(string metodo, string ruta)
    {
        var tokens = new List<string?>
        {
            null,
            new TokenSeguridad { EmitidoHaceSegundos = 7200 }.Firmar(),
            new TokenSeguridad { EmitidoHaceSegundos = -3600 }.Firmar(),
            new TokenSeguridad { ConHs256 = true }.Firmar(),
            "esto-no-es-un-token",
        };
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);

        foreach (var token in tokens)
        {
            using var cliente = factory.CreateClient();
            cliente.DefaultRequestHeaders.Authorization =
                token is null ? null : new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
            using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

            using var respuesta = await cliente.SendAsync(peticion);

            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        }

        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>
    /// QX-C.3: un usuario válido cuyo rol o módulo no permite la acción recibe 403. Al menos una fila
    /// por controller.
    /// </summary>
    [Theory]
    [InlineData(CuentasPrueba.ServicioCe, "GET", "/api/interna/bitacora")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/bitacora")]
    [InlineData(CuentasPrueba.ServicioCe, "GET", "/api/interna/programa")]
    [InlineData(CuentasPrueba.ServicioCe, "GET", "/api/interna/salas")]
    [InlineData(CuentasPrueba.SalasLimpieza, "POST", "/api/interna/salas")]
    [InlineData(CuentasPrueba.SalasLimpieza, "GET", "/api/interna/solicitudes-cirugia")]
    [InlineData(CuentasPrueba.SalasJefe, "POST", "/api/interna/solicitudes-cirugia/QX-SOL-T-2907/programacion")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/requisiciones")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/anestesia")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/terminacion")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/consumos")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/entrega")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2901/equipo")]
    [InlineData(CuentasPrueba.Circulante, "POST", "/api/interna/cirugias/QX-T-2906/estudios-imagen")]
    [InlineData(CuentasPrueba.SalasJefe, "POST", "/api/interna/cirugias/QX-T-2906/incidencias")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/medicamentos")]
    [InlineData(CuentasPrueba.Anestesia, "POST", "/api/interna/cirugias/QX-T-2906/nota-postoperatoria")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2901/cancelacion")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/interna/cirugias/QX-T-2906/sangre/adicionales")]
    [InlineData(CuentasPrueba.SalasJefe, "POST", "/api/interna/cirugias/QX-T-2901/verificacion")]
    [InlineData(CuentasPrueba.ServicioCe, "GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData(CuentasPrueba.Cirujano, "GET", "/api/externa/v1/cirugias")]
    [InlineData(CuentasPrueba.Cirujano, "GET", "/api/externa/v1/procedimientos")]
    [InlineData(CuentasPrueba.Cirujano, "POST", "/api/externa/v1/solicitudes-cirugia")]
    public async Task Usuario_SinPermiso_403(string cuenta, string metodo, string ruta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

        using var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Contains(CodigosError.SinPermiso, await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>
    /// QX-C.4: una cirugía terminada o cancelada ya no se cambia; sangre e imagen solo se piden con la
    /// cirugía en curso, y los medicamentos no se piden si está cancelada o terminada.
    /// </summary>
    [Theory]
    [InlineData("reprogramar", CasosComunesPrueba.Terminada)]
    [InlineData("reprogramar", CasosComunesPrueba.Cancelada)]
    [InlineData("suspender", CasosComunesPrueba.Terminada)]
    [InlineData("suspender", CasosComunesPrueba.Cancelada)]
    [InlineData("cancelar", CasosComunesPrueba.Terminada)]
    [InlineData("cancelar", CasosComunesPrueba.Cancelada)]
    [InlineData("asignar-integrante", CasosComunesPrueba.Terminada)]
    [InlineData("asignar-integrante", CasosComunesPrueba.Cancelada)]
    [InlineData("asignar-encargado", CasosComunesPrueba.Terminada)]
    [InlineData("asignar-encargado", CasosComunesPrueba.Cancelada)]
    [InlineData("verificar", CasosComunesPrueba.Terminada)]
    [InlineData("verificar", CasosComunesPrueba.Cancelada)]
    [InlineData("registrar-fase", CasosComunesPrueba.Terminada)]
    [InlineData("registrar-fase", CasosComunesPrueba.Cancelada)]
    [InlineData("registrar-conteo", CasosComunesPrueba.Terminada)]
    [InlineData("registrar-conteo", CasosComunesPrueba.Cancelada)]
    [InlineData("terminar", CasosComunesPrueba.Terminada)]
    [InlineData("terminar", CasosComunesPrueba.Cancelada)]
    [InlineData("registrar-anestesia", CasosComunesPrueba.Cancelada)]
    [InlineData("registrar-consumo", CasosComunesPrueba.Cancelada)]
    [InlineData("registrar-nota", CasosComunesPrueba.Cancelada)]
    [InlineData("entregar", CasosComunesPrueba.Cancelada)]
    [InlineData("pedir-sangre", CasosComunesPrueba.Programada)]
    [InlineData("pedir-sangre", CasosComunesPrueba.EnPreparacion)]
    [InlineData("pedir-sangre", CasosComunesPrueba.Suspendida)]
    [InlineData("pedir-sangre", CasosComunesPrueba.Terminada)]
    [InlineData("pedir-sangre", CasosComunesPrueba.Cancelada)]
    [InlineData("pedir-imagen", CasosComunesPrueba.Programada)]
    [InlineData("pedir-imagen", CasosComunesPrueba.EnPreparacion)]
    [InlineData("pedir-imagen", CasosComunesPrueba.Suspendida)]
    [InlineData("pedir-imagen", CasosComunesPrueba.Terminada)]
    [InlineData("pedir-imagen", CasosComunesPrueba.Cancelada)]
    [InlineData("pedir-medicamentos", CasosComunesPrueba.Terminada)]
    [InlineData("pedir-medicamentos", CasosComunesPrueba.Cancelada)]
    public async Task Cirugia_EnUnEstadoQueNoLoPermite_409(string nombre, string folio)
    {
        var accion = Acciones.Todas[nombre];
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, accion.Cuenta);
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);

        using var respuesta = await accion.EnviarAsync(cliente, folio);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido);
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }
}
