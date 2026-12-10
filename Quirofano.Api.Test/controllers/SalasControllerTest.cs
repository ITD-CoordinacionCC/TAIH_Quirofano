using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-01: administrar salas quirúrgicas. Una prueba por caso de uso, por el controller.</summary>
public class SalasControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    private const string Personal = CuentasPrueba.SalasEnfermeria;
    private const string SecretoPersonal = CuentasPrueba.SecretoSalasEnfermeria;

    /// <summary>QX-01.1: registrar una sala con clave, nombre, tipo y estado.</summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe, "SALA-T10|Quirófano de prueba 10|GENERAL|DISPONIBLE")]
    [InlineData(CuentasPrueba.Cirujano, CuentasPrueba.SecretoCirujano, "SALA-T11|Quirófano de prueba 11|URGENCIAS|EN_MANTENIMIENTO")]
    public async Task RegistrarSala_DatosValidos_LaGuarda(string usuario, string secreto, string sala)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, usuario, secreto);
        var clave = sala.Split('|')[0];

        using var respuesta = await cliente.PostAsync(Rutas.Salas, ApiCliente.CuerpoSala(sala));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Sala);
        Assert.Equal(clave, atributos.GetProperty("claveSala").GetString());
        Assert.False(atributos.TryGetProperty("id", out _));
        var guardadas = await ApiCliente.ConsultarSalasAsync(cliente);
        Assert.Equal(sala[(clave.Length + 1)..], guardadas[clave]);
    }

    /// <summary>QX-01.2: rechazar una sala con una clave que ya existe, sin cambiar la existente.</summary>
    [Theory]
    [InlineData("SALA-01|Otro quirófano|URGENCIAS|EN_USO", "Quirófano 1|GENERAL|DISPONIBLE")]
    public async Task RegistrarSala_ClaveExistente_Responde409(string sala, string guardadaEsperada)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Salas, ApiCliente.CuerpoSala(sala));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.SalaDuplicada);
        var guardadas = await ApiCliente.ConsultarSalasAsync(cliente);
        Assert.Equal(guardadaEsperada, guardadas[sala.Split('|')[0]]);
    }

    /// <summary>QX-01.3: rechazar datos faltantes o un tipo o estado que no existe, sin guardar nada.</summary>
    [Theory]
    [InlineData("""{"data":{"type":"sala","attributes":{"nombre":"Quirófano 20","tipo":"GENERAL","estado":"DISPONIBLE"}}}""", CodigosError.ClaveSalaInvalida, "")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-LARGA-21","nombre":"Quirófano 21","tipo":"GENERAL","estado":"DISPONIBLE"}}}""", CodigosError.ClaveSalaInvalida, "SALA-LARGA-21")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T22","nombre":" ","tipo":"GENERAL","estado":"DISPONIBLE"}}}""", CodigosError.NombreSalaInvalido, "SALA-T22")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T23","nombre":"Quirófano 23","tipo":"QUIMICA","estado":"DISPONIBLE"}}}""", CodigosError.TipoSalaInvalido, "SALA-T23")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T24","nombre":"Quirófano 24","tipo":"general","estado":"DISPONIBLE"}}}""", CodigosError.TipoSalaInvalido, "SALA-T24")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T25","nombre":"Quirófano 25","tipo":"GENERAL","estado":"ROTA"}}}""", CodigosError.EstadoSalaInvalido, "SALA-T25")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T26","nombre":"Quirófano 26","tipo":"GENERAL"}}}""", CodigosError.EstadoSalaInvalido, "SALA-T26")]
    [InlineData("""{"claveSala":"SALA-T27","nombre":"Quirófano 27","tipo":"GENERAL","estado":"DISPONIBLE"}""", CodigosError.SolicitudInvalida, "SALA-T27")]
    [InlineData("""{"data":{"type":"sala","attributes":{"claveSala":"SALA-T28",""", CodigosError.SolicitudInvalida, "SALA-T28")]
    public async Task RegistrarSala_DatosInvalidos_Responde400SinGuardar(string cuerpo, string codigoError, string clave)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Salas, ApiCliente.Json(cuerpo));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, codigoError);
        Assert.DoesNotContain(clave, (await ApiCliente.ConsultarSalasAsync(cliente)).Keys);
    }

    /// <summary>QX-01.4: consultar las salas con su tipo y estado; lo puede hacer cualquier rol.</summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasLimpieza, CuentasPrueba.SecretoSalasLimpieza,
        "SALA-01|Quirófano 1|GENERAL|DISPONIBLE;SALA-02|Quirófano 2|GENERAL|DISPONIBLE;SALA-03|Quirófano 3|TRAUMATOLOGIA_ORTOPEDIA|DISPONIBLE;SALA-04|Quirófano 4|GINECOOBSTETRICIA|DISPONIBLE;SALA-05|Quirófano 5|URGENCIAS|DISPONIBLE")]
    public async Task ConsultarSalas_CualquierRol_RegresaTipoYEstado(string usuario, string secreto, string salasEsperadas)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, usuario, secreto);

        var guardadas = await ApiCliente.ConsultarSalasAsync(cliente);

        foreach (var sala in salasEsperadas.Split(';'))
        {
            var clave = sala.Split('|')[0];
            Assert.Equal(sala[(clave.Length + 1)..], guardadas[clave]);
        }
    }

    /// <summary>QX-01.5: cambiar el estado de una sala a cada uno de los estados.</summary>
    [Theory]
    [InlineData(SalasPrueba.ParaEstado, EstadosSala.EnUso)]
    [InlineData(SalasPrueba.ParaEstado, EstadosSala.EnLimpieza)]
    [InlineData(SalasPrueba.ParaEstado, EstadosSala.EnMantenimiento)]
    [InlineData(SalasPrueba.ParaEstado, EstadosSala.FueraDeServicio)]
    [InlineData(SalasPrueba.ParaEstado, EstadosSala.Disponible)]
    public async Task CambiarEstado_EstadoValido_LoGuarda(string claveSala, string estado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe);

        using var respuesta = await ApiCliente.CambiarEstadoAsync(cliente, claveSala, estado);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.Sala);
        Assert.Equal(estado, atributos.GetProperty("estado").GetString());
        Assert.EndsWith($"|{estado}", (await ApiCliente.ConsultarSalasAsync(cliente))[claveSala]);
    }

    /// <summary>QX-01.5: rechazar un estado que no existe o una sala que no existe, sin cambiar nada.</summary>
    [Theory]
    [InlineData(SalasPrueba.SinCambios, "ROTA", HttpStatusCode.BadRequest, CodigosError.EstadoSalaInvalido)]
    [InlineData(SalasPrueba.SinCambios, "en_uso", HttpStatusCode.BadRequest, CodigosError.EstadoSalaInvalido)]
    [InlineData("SALA-99", EstadosSala.EnUso, HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada)]
    [InlineData(SalasPrueba.SinCambios + "-LARGA", EstadosSala.EnUso, HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada)]
    public async Task CambiarEstado_Rechazado_NoCambiaNada(string claveSala, string estado, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe);

        using var respuesta = await ApiCliente.CambiarEstadoAsync(cliente, claveSala, estado);

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        var guardadas = await ApiCliente.ConsultarSalasAsync(cliente);
        Assert.EndsWith($"|{SalasPrueba.EstadoSinCambios}", guardadas[SalasPrueba.SinCambios]);
        Assert.DoesNotContain("SALA-99", guardadas.Keys);
    }

    /// <summary>QX-01.6: autorizar el acceso al personal asignado a la cirugía que se hace en la sala.</summary>
    [Theory]
    [InlineData(SalasPrueba.ConCirugia, SalasPrueba.PersonalEnCurso, SalasPrueba.FolioEnCurso)]
    [InlineData(SalasPrueba.SinCambios, SalasPrueba.PersonalEnPreparacion, SalasPrueba.FolioEnPreparacion)]
    public async Task AccesoSala_PersonalAsignado_LoAutoriza(string claveSala, string personalUuid, string folioEsperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, Personal, SecretoPersonal);

        using var respuesta = await cliente.GetAsync(Rutas.AccesoSala(claveSala, personalUuid));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.AccesoSala);
        Assert.Equal(claveSala, atributos.GetProperty("claveSala").GetString());
        Assert.Equal(personalUuid, atributos.GetProperty("personalUuid").GetString());
        Assert.True(atributos.GetProperty("autorizado").GetBoolean());
        Assert.Equal(folioEsperado, atributos.GetProperty("folioCirugia").GetString());
    }

    /// <summary>
    /// QX-01.7: negar el acceso a quien no está asignado a la cirugía que se hace en la sala: sin
    /// asignación, asignado a una cirugía ya terminada o asignado a una cirugía de otra sala.
    /// </summary>
    [Theory]
    [InlineData(SalasPrueba.ConCirugia, SalasPrueba.PersonalSinAsignar)]
    [InlineData(SalasPrueba.ConCirugia, SalasPrueba.PersonalCirugiaTerminada)]
    [InlineData(SalasPrueba.ConCirugia, SalasPrueba.PersonalEnPreparacion)]
    public async Task AccesoSala_PersonalNoAsignado_LoNiega(string claveSala, string personalUuid)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, Personal, SecretoPersonal);

        using var respuesta = await cliente.GetAsync(Rutas.AccesoSala(claveSala, personalUuid));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var atributos = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.AccesoSala);
        Assert.False(atributos.GetProperty("autorizado").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, atributos.GetProperty("folioCirugia").ValueKind);
    }

    /// <summary>QX-01.6 y QX-01.7: una sala que no existe responde 404.</summary>
    [Theory]
    [InlineData("SALA-99", SalasPrueba.PersonalEnCurso)]
    [InlineData(SalasPrueba.ConCirugia + "-LARGA", SalasPrueba.PersonalEnCurso)]
    public async Task AccesoSala_SalaNoExiste_Responde404(string claveSala, string personalUuid)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, Personal, SecretoPersonal);

        using var respuesta = await cliente.GetAsync(Rutas.AccesoSala(claveSala, personalUuid));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.NotFound, CodigosError.SalaNoEncontrada);
    }

    /// <summary>Solo jefe, cirujano y anestesiólogo administran salas; las cuentas de servicio no usan la API interna.</summary>
    [Theory]
    [InlineData(CuentasPrueba.SalasLimpieza, CuentasPrueba.SecretoSalasLimpieza, "POST")]
    [InlineData(CuentasPrueba.SalasEnfermeria, CuentasPrueba.SecretoSalasEnfermeria, "PATCH")]
    [InlineData(CuentasPrueba.PisoHos, CuentasPrueba.SecretoPisoHos, "GET")]
    public async Task Salas_RolSinPermiso_Responde403SinCambios(string usuario, string secreto, string metodo)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, usuario, secreto);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), metodo == "PATCH" ? Rutas.EstadoSala(SalasPrueba.SinCambios) : Rutas.Salas)
        {
            Content = metodo == "PATCH"
                ? ApiCliente.CuerpoEstado(EstadosSala.EnUso)
                : ApiCliente.CuerpoSala("SALA-T30|Quirófano 30|GENERAL|DISPONIBLE"),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        using var jefe = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.SalasJefe, CuentasPrueba.SecretoSalasJefe);
        var guardadas = await ApiCliente.ConsultarSalasAsync(jefe);
        Assert.DoesNotContain("SALA-T30", guardadas.Keys);
        Assert.EndsWith($"|{SalasPrueba.EstadoSinCambios}", guardadas[SalasPrueba.SinCambios]);
    }

    /// <summary>Ningún endpoint del controller responde sin token.</summary>
    [Theory]
    [InlineData("GET", Rutas.Salas)]
    [InlineData("POST", Rutas.Salas)]
    [InlineData("PATCH", Rutas.Salas + "/SALA-01/estado")]
    [InlineData("GET", Rutas.Salas + "/SALA-02/accesos/" + SalasPrueba.PersonalEnCurso)]
    public async Task Salas_SinToken_Responde401(string metodo, string ruta)
    {
        using var cliente = factory.CreateClient();
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta)
        {
            Content = ApiCliente.CuerpoEstado(EstadosSala.EnUso),
        };

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }
}
