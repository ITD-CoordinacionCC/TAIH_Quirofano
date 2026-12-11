using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-15.4: si el guardado de la acción falla después de cambiar el estado de la sala, la sala no cambia.</summary>
public class BitacoraRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(BitacoraPrueba.SalaRollback)]
    public async Task RegistrarLimpieza_FallaAMitad_HaceRollback(string claveSala)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.BitacoraLimpieza);
        var cuerpo = JsonSerializer.Serialize(new
        {
            data = new { type = TiposRespuesta.AccionBitacora, attributes = new { tipo = Bitacora.LimpiezaRutina, claveSala } },
        });

        using var respuesta = await cliente.PostAsync(Rutas.Bitacora, ApiCliente.Json(cuerpo));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        Assert.EndsWith($"|{EstadosSala.Disponible}", (await ApiCliente.ConsultarSalasAsync(cliente))[claveSala]);
    }
}
