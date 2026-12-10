using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-06.6: si la suspensión falla a mitad del guardado, no queda la verificación y la cirugía sigue programada.</summary>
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
}
