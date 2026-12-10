using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-09.1: si el guardado falla a mitad, no queda la nota ni sus piezas.</summary>
public class NotaPostoperatoriaRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(NotaPrueba.Rollback)]
    public async Task Registrar_FallaAMitad_HaceRollback(string folioCirugia)
    {
        using var cirujano = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Nota);
        var atributos = new
        {
            procedimientoRealizado = "Apendicectomía",
            hallazgos = "Apéndice inflamado",
            sangradoMl = 30,
            complicaciones = "Ninguna",
            piezasPatologia = new List<string> { "Apéndice cecal" },
            cirujanoUuid = NotaPrueba.CirujanoUuid,
        };

        using var respuesta = await cirujano.PostAsync(Rutas.Nota(folioCirugia), ApiCliente.CuerpoNota(atributos));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        using var consulta = await cirujano.GetAsync(Rutas.Nota(folioCirugia));
        var nota = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.NotaPostoperatoria);
        Assert.Equal(JsonValueKind.Null, nota.GetProperty("nota").ValueKind);
    }
}
