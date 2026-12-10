using System.Net;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-08.1: si el guardado falla a mitad, no queda el registro ni sus medicamentos.</summary>
public class AnestesiaRollbackTest(QuirofanoApiFallaGuardadoFactory factory) : IClassFixture<QuirofanoApiFallaGuardadoFactory>
{
    [Theory]
    [InlineData(AnestesiaPrueba.Rollback)]
    public async Task Registrar_FallaAMitad_HaceRollback(string folioCirugia)
    {
        using var anestesia = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.Anestesia);
        var atributos = new
        {
            tipoAnestesia = "GENERAL",
            clasificacionAsa = 2,
            horaInicio = "2026-12-10T06:05:00",
            anestesiologoUuid = AnestesiaPrueba.AnestesiologoUuid,
            medicamentos = new List<object> { new { nombre = "Propofol", dosis = "150 mg", via = "INTRAVENOSA" } },
            eventos = new List<object> { new { hora = "2026-12-10T06:10:00", descripcion = "Intubación" } },
        };

        using var respuesta = await anestesia.PostAsync(Rutas.Anestesia(folioCirugia), ApiCliente.CuerpoAnestesia(atributos));

        Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
        using var consulta = await anestesia.GetAsync(Rutas.Anestesia(folioCirugia));
        var registro = await ApiCliente.AtributosAsync(consulta, TiposRespuesta.RegistroAnestesico);
        Assert.Equal(JsonValueKind.Null, registro.GetProperty("anestesia").ValueKind);
    }
}
