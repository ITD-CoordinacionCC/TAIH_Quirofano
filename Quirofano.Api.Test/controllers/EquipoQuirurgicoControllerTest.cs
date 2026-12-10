using System.Net;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>QX-05: asignar el equipo quirúrgico. Una prueba por caso de uso, por los controllers.</summary>
public class EquipoQuirurgicoControllerTest(QuirofanoApiFactory factory) : IClassFixture<QuirofanoApiFactory>
{
    /// <summary>
    /// QX-05.1: el jefe asigna cirujano, ayudante, anestesiólogo, instrumentista, circulante,
    /// residente y perfusionista; Trabajo Social valida a cada uno y su nombre queda en el equipo.
    /// </summary>
    [Theory]
    [InlineData(EquipoPrueba.Completa, "0193a5b0-0000-7000-8000-0000000005b")]
    public async Task AsignarEquipo_Completo_QuedanTodosLosRoles(string folioCirugia, string prefijoPersona)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);
        var esperado = RolesEquipo.Todos.Select((rol, i) => $"{prefijoPersona}{i}|{rol}").ToList();

        foreach (var integrante in esperado)
        {
            var (persona, rol) = (integrante.Split('|')[0], integrante.Split('|')[1]);

            using var respuesta = await cliente.PostAsync(Rutas.Equipo(folioCirugia), ApiCliente.CuerpoIntegrante(persona, rol));

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var asignado = await ApiCliente.AtributosAsync(respuesta, TiposRespuesta.IntegranteEquipo);
            Assert.Equal(folioCirugia, asignado.GetProperty("folioCirugia").GetString());
            Assert.Equal(persona, asignado.GetProperty("personalUuid").GetString());
            Assert.Equal(rol, asignado.GetProperty("rol").GetString());
            Assert.Equal(ModulosFalsos.NombrePersona(persona), asignado.GetProperty("nombreCompleto").GetString());
            Assert.False(asignado.TryGetProperty("id", out _));
            Assert.True(ModulosFalsos.ConsultasPersonal.ContainsKey(persona));
        }

        Assert.Equal(esperado, await ApiCliente.EquipoAsync(factory, folioCirugia));
    }

    /// <summary>
    /// QX-05.2: Trabajo Social debe conocer a la persona y tenerla activa; si no la conoce, está
    /// inactiva o no responde, no se asigna.
    /// </summary>
    [Theory]
    [InlineData(ModulosFalsos.PersonalNoExiste, HttpStatusCode.NotFound, CodigosError.PersonalNoEncontrado)]
    [InlineData(ModulosFalsos.PersonalInactivo, HttpStatusCode.Conflict, CodigosError.PersonalInactivo)]
    [InlineData(ModulosFalsos.PersonalTrabajoSocialCaido, HttpStatusCode.ServiceUnavailable, CodigosError.TrabajoSocialNoDisponible)]
    [InlineData(ModulosFalsos.PersonalTrabajoSocialSinConexion, HttpStatusCode.ServiceUnavailable, CodigosError.TrabajoSocialNoDisponible)]
    [InlineData(ModulosFalsos.PersonalRespuestaInvalida, HttpStatusCode.ServiceUnavailable, CodigosError.TrabajoSocialNoDisponible)]
    public async Task AsignarIntegrante_TrabajoSocialLaRechaza_NoSeAsigna(string persona, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await cliente.PostAsync(
            Rutas.Equipo(EquipoPrueba.SinCambios), ApiCliente.CuerpoIntegrante(persona, RolesEquipo.Ayudante));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        Assert.True(ModulosFalsos.ConsultasPersonal.ContainsKey(persona));
        Assert.Empty(await ApiCliente.EquipoAsync(factory, EquipoPrueba.SinCambios));
    }

    /// <summary>
    /// QX-05.3: nadie, incluido el cirujano, puede estar en otra cirugía al mismo tiempo. Una
    /// cirugía cancelada no lo ocupa, y una que empieza cuando termina otra no se empalma.
    /// </summary>
    [Theory]
    [InlineData(EquipoPrueba.Empalmada, EquipoPrueba.Ocupada, RolesEquipo.Cirujano, HttpStatusCode.Conflict)]
    [InlineData(EquipoPrueba.Empalmada, EquipoPrueba.Ocupada, RolesEquipo.Ayudante, HttpStatusCode.Conflict)]
    [InlineData(EquipoPrueba.Empalmada, EquipoPrueba.EnCancelada, RolesEquipo.Cirujano, HttpStatusCode.Created)]
    [InlineData(EquipoPrueba.Contigua, EquipoPrueba.Ocupada, RolesEquipo.Cirujano, HttpStatusCode.Created)]
    public async Task AsignarIntegrante_EnOtraCirugia_NoSeEmpalma(string folioCirugia, string persona, string rol, HttpStatusCode esperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Equipo(folioCirugia), ApiCliente.CuerpoIntegrante(persona, rol));

        Assert.Equal(esperado, respuesta.StatusCode);
        var asignada = (await ApiCliente.EquipoAsync(factory, folioCirugia)).Contains($"{persona}|{rol}");
        Assert.Equal(esperado == HttpStatusCode.Created, asignada);
        if (esperado == HttpStatusCode.Conflict)
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.PersonalNoDisponible);
        }
    }

    /// <summary>QX-05.4: un rol que no existe, o una asignación sin persona, se rechaza sin consultar a Trabajo Social.</summary>
    [Theory]
    [InlineData(EquipoPrueba.Nueva, "ENFERMERA", CodigosError.RolEquipoInvalido)]
    [InlineData(EquipoPrueba.Nueva, "cirujano", CodigosError.RolEquipoInvalido)]
    [InlineData(EquipoPrueba.Nueva, "", CodigosError.RolEquipoInvalido)]
    [InlineData(EquipoPrueba.Nueva, null, CodigosError.RolEquipoInvalido)]
    [InlineData(null, RolesEquipo.Cirujano, CodigosError.PersonalUuidInvalido)]
    [InlineData("00000000-0000-0000-0000-000000000000", RolesEquipo.Cirujano, CodigosError.PersonalUuidInvalido)]
    public async Task AsignarIntegrante_RolInvalido_SeRechaza(string? persona, string? rol, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await cliente.PostAsync(Rutas.Equipo(EquipoPrueba.SinCambios), ApiCliente.CuerpoIntegrante(persona, rol));

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.BadRequest, codigoError);
        Assert.False(ModulosFalsos.ConsultasPersonal.ContainsKey(EquipoPrueba.Nueva));
        Assert.Empty(await ApiCliente.EquipoAsync(factory, EquipoPrueba.SinCambios));
    }

    /// <summary>QX-05.5: la misma persona no se asigna dos veces con el mismo rol; con otro rol, sí.</summary>
    [Theory]
    [InlineData(RolesEquipo.Ayudante, HttpStatusCode.Conflict)]
    [InlineData(RolesEquipo.Residente, HttpStatusCode.Created)]
    public async Task AsignarIntegrante_MismaPersonaMismoRol_SeRechaza(string rol, HttpStatusCode esperado)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);
        var folio = EquipoPrueba.ConRepetida;

        using var respuesta = await cliente.PostAsync(Rutas.Equipo(folio), ApiCliente.CuerpoIntegrante(EquipoPrueba.Repetida, rol));

        Assert.Equal(esperado, respuesta.StatusCode);
        var equipo = await ApiCliente.EquipoAsync(factory, folio);
        Assert.Single(equipo, integrante => integrante == $"{EquipoPrueba.Repetida}|{rol}");
        if (esperado == HttpStatusCode.Conflict)
        {
            await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Conflict, CodigosError.IntegranteDuplicado);
        }
    }

    /// <summary>QX-C.4: no se cambia el equipo de una cirugía terminada; tampoco el de una que no existe.</summary>
    [Theory]
    [InlineData(EquipoPrueba.Terminada, HttpStatusCode.Conflict, CodigosError.EstadoCirugiaInvalido)]
    [InlineData("QX-2026-999999", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    [InlineData("QX-2026-999999-FOLIO-LARGO", HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada)]
    public async Task AsignarIntegrante_CirugiaNoPermite_SeRechaza(string folioCirugia, HttpStatusCode status, string codigoError)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);

        using var respuesta = await cliente.PostAsync(
            Rutas.Equipo(folioCirugia), ApiCliente.CuerpoIntegrante(EquipoPrueba.Nueva, RolesEquipo.Cirujano));
        using var consulta = await cliente.GetAsync(Rutas.Equipo(folioCirugia));

        await ErroresEsperados.AfirmarAsync(respuesta, status, codigoError);
        if (status == HttpStatusCode.NotFound)
        {
            await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.NotFound, CodigosError.CirugiaNoEncontrada);
        }
        else
        {
            Assert.Empty(await ApiCliente.EquipoAsync(factory, folioCirugia));
        }
    }

    /// <summary>Solo el jefe de quirófano asigna el equipo (equipo.md, "Roles"); el cirujano, la circulante y un módulo externo reciben 403.</summary>
    [Theory]
    [InlineData(CuentasPrueba.Cirujano)]
    [InlineData(CuentasPrueba.Circulante)]
    [InlineData(CuentasPrueba.ServicioCe)]
    public async Task Equipo_RolSinPermiso_403(string cuenta)
    {
        using var cliente = await ApiCliente.CrearConTokenAsync(factory, cuenta);

        using var consulta = await cliente.GetAsync(Rutas.Equipo(EquipoPrueba.SinCambios));
        using var asignacion = await cliente.PostAsync(
            Rutas.Equipo(EquipoPrueba.SinCambios), ApiCliente.CuerpoIntegrante(EquipoPrueba.Nueva, RolesEquipo.Cirujano));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        await ErroresEsperados.AfirmarAsync(asignacion, HttpStatusCode.Forbidden, CodigosError.SinPermiso);
        Assert.Empty(await ApiCliente.EquipoAsync(factory, EquipoPrueba.SinCambios));
    }

    [Theory]
    [InlineData(EquipoPrueba.SinCambios)]
    public async Task Equipo_SinToken_401(string folioCirugia)
    {
        using var cliente = factory.CreateClient();

        using var consulta = await cliente.GetAsync(Rutas.Equipo(folioCirugia));
        using var asignacion = await cliente.PostAsync(
            Rutas.Equipo(folioCirugia), ApiCliente.CuerpoIntegrante(EquipoPrueba.Nueva, RolesEquipo.Cirujano));

        await ErroresEsperados.AfirmarAsync(consulta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        await ErroresEsperados.AfirmarAsync(asignacion, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }
}
