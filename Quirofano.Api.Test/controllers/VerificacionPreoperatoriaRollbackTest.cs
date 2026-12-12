using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>
/// QX-06.6: si la suspensión falla a mitad del guardado, no queda la verificación y la cirugía sigue
/// programada. Si la cirugía cambia mientras responden los otros módulos, se vuelve a validar.
/// </summary>
public class VerificacionPreoperatoriaRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(VerificacionPrueba.Rollback, "AYUNO_CUMPLIDO")]
    public async Task RegistrarVerificacion_FallaAMitad_HaceRollback(string folioCirugia, string noCumplido)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(noCumplido));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var verificacion = await ApiCliente.VerificacionAsync(factory, folioCirugia);
        Assert.Equal(EstadosCirugia.Programada, verificacion.GetProperty("estadoCirugia").GetString());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
    }

    /// <summary>
    /// La consulta a los otros módulos va fuera de la transacción: el jefe puede cambiar al encargado
    /// mientras responden, sin esperar, y entonces la verificación ya no es de quien la registraba.
    /// </summary>
    [Theory]
    [InlineData(VerificacionPrueba.CambiaDuranteLaConsulta, CuentasPrueba.VerificacionAnestesia)]
    public async Task RegistrarVerificacion_CambiaElEncargadoDuranteLaConsulta_SeRechaza(string folioCirugia, string nuevoEncargado)
    {
        using var encargada = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.VerificacionEnfermeria);

        using var respuesta = await encargada.PostAsync(Rutas.Verificacion(folioCirugia), ApiCliente.CuerpoVerificacion(""));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.NoEsEncargado);
        var verificacion = await ApiCliente.VerificacionAsync(factory, folioCirugia);
        Assert.Equal(TokenSeguridad.Personal(nuevoEncargado), verificacion.GetProperty("encargado").GetString());
        Assert.Equal(EstadosCirugia.Programada, verificacion.GetProperty("estadoCirugia").GetString());
        Assert.Equal(JsonValueKind.Null, verificacion.GetProperty("ultimaVerificacion").ValueKind);
    }
}
