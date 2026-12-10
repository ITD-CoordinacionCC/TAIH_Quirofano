using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-07.1: si la pausa quirúrgica falla a mitad del guardado, la fase no queda y la cirugía sigue en preparación.</summary>
public class CirugiaSeguraRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(CirugiaSeguraPrueba.Rollback)]
    public async Task RegistrarPausa_FallaAMitad_HaceRollback(string folioCirugia)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Circulante);

        using var respuesta = await cliente.PostAsync(
            Rutas.Fase(folioCirugia, CirugiaSegura.PausaQuirurgica), ApiCliente.CuerpoFase(CirugiaSegura.Puntos[CirugiaSegura.PausaQuirurgica]));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        var lista = await ApiCliente.CirugiaSeguraAsync(factory, folioCirugia);
        Assert.Equal(EstadosCirugia.EnPreparacion, lista.GetProperty("estadoCirugia").GetString());
        Assert.Equal([CirugiaSegura.Entrada], await ApiCliente.FasesRegistradasAsync(factory, folioCirugia));
    }
}
