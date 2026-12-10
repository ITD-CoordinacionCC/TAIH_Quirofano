using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-01 desde la página de salas: una prueba por caso de uso.</summary>
public class SalasPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-01.4: la página muestra las salas con su tipo y estado.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, "SALA-01|Quirófano 1|GENERAL;SALA-03|Quirófano 3|TRAUMATOLOGIA_ORTOPEDIA;SALA-05|Quirófano 5|URGENCIAS")]
    public async Task ConsultarSalas_CualquierRol_MuestraTipoYEstado(string usuario, string secreto, string salasEsperadas)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas);

        foreach (var dato in salasEsperadas.Split(';').SelectMany(sala => sala.Split('|')))
        {
            Assert.Contains($"<td>{dato}</td>", html);
        }

        Assert.Contains("<td>DISPONIBLE</td>", html);
    }

    /// <summary>QX-01.1: registrar una sala desde la página.</summary>
    [Theory]
    [InlineData("SALA-W10|Quirófano web 10|GINECOOBSTETRICIA|EN_LIMPIEZA")]
    public async Task RegistrarSala_DatosValidos_LaMuestra(string sala)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await RegistrarAsync(cliente, sala);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        var datos = sala.Split('|');
        Assert.Contains($"Se registró la sala {datos[0]}.", html);
        Assert.All(datos, dato => Assert.Contains($"<td>{dato}</td>", html));
    }

    /// <summary>
    /// QX-01.2 y QX-01.3: la página muestra el rechazo (clave repetida, dato faltante o tipo que no
    /// existe) y no guarda la sala.
    /// </summary>
    [Theory]
    [InlineData("SALA-01|Otro quirófano|GENERAL|DISPONIBLE", "Ya existe una sala con la clave SALA-01.", "Otro quirófano")]
    [InlineData("SALA-W11| |GENERAL|DISPONIBLE", "El nombre de la sala es obligatorio.", "SALA-W11")]
    [InlineData("SALA-W12|Quirófano web 12|QUIMICA|DISPONIBLE", "El tipo de sala debe ser GENERAL, TRAUMATOLOGIA_ORTOPEDIA, GINECOOBSTETRICIA o URGENCIAS.", "SALA-W12")]
    public async Task RegistrarSala_Rechazada_MuestraElErrorSinGuardar(string sala, string mensajeEsperado, string noGuardado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await RegistrarAsync(cliente, sala);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain($"<td>{noGuardado}</td>", await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas));
    }

    /// <summary>QX-01.5: cambiar el estado de una sala desde la página.</summary>
    [Theory]
    [InlineData(SalasWebPrueba.ParaEstado, "FUERA_DE_SERVICIO")]
    public async Task CambiarEstado_EstadoValido_LoMuestra(string claveSala, string estado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await CambiarEstadoAsync(cliente, claveSala, estado);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas);
        Assert.Contains($"La sala {claveSala} quedó en {estado}.", html);
        Assert.Contains($"<td>{claveSala}</td>", html);
    }

    /// <summary>QX-01.5: la página muestra el rechazo de un estado o de una sala que no existe.</summary>
    [Theory]
    [InlineData(SalasWebPrueba.ConCirugia, "ROTA", "El estado de la sala debe ser DISPONIBLE, EN_USO, EN_LIMPIEZA, EN_MANTENIMIENTO o FUERA_DE_SERVICIO.")]
    [InlineData("SALA-99", "EN_USO", "La sala SALA-99 no existe.")]
    public async Task CambiarEstado_Rechazado_MuestraElError(string claveSala, string estado, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await CambiarEstadoAsync(cliente, claveSala, estado);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
    }

    /// <summary>Un rol que no administra salas no ve los formularios, y la API rechaza lo que envíe.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, "SALA-W13|Quirófano web 13|GENERAL|DISPONIBLE")]
    public async Task RegistrarSala_RolSinPermiso_MuestraElRechazo(string usuario, string secreto, string sala)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        Assert.DoesNotContain("registro-sala", await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas));

        using var respuesta = await RegistrarAsync(cliente, sala);

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("<td>SALA-W13</td>", await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas));
    }

    /// <summary>Los formularios de la página exigen el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.Registrar)]
    [InlineData(Rutas.CambiarEstado)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["claveSala"] = SalasWebPrueba.ConCirugia,
            ["estado"] = "EN_LIMPIEZA",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("<td>EN_USO</td>", await WebCliente.LeerPaginaAsync(cliente, Rutas.Salas));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    private static Task<HttpResponseMessage> RegistrarAsync(HttpClient cliente, string sala)
    {
        var datos = sala.Split('|');
        return WebCliente.EnviarFormularioAsync(cliente, Rutas.Salas, Rutas.Registrar, new Dictionary<string, string>
        {
            ["Registro.ClaveSala"] = datos[0],
            ["Registro.Nombre"] = datos[1],
            ["Registro.Tipo"] = datos[2],
            ["Registro.Estado"] = datos[3],
        });
    }

    private static Task<HttpResponseMessage> CambiarEstadoAsync(HttpClient cliente, string claveSala, string estado) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Salas, Rutas.CambiarEstado, new Dictionary<string, string>
        {
            ["claveSala"] = claveSala,
            ["estado"] = estado,
        });
}
