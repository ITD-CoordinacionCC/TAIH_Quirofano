using System.Net;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-22 desde la página de medicamentos.</summary>
public class MedicamentosPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>
    /// QX-22.1: el anestesiólogo pide los medicamentos; Farmacia los recibe y la página muestra el
    /// folio del despacho, avisando que la cirugía no tiene las alergias validadas.
    /// </summary>
    [Theory]
    [InlineData(MedicamentosWebPrueba.ParaPedir, MedicamentosWebPrueba.PacienteParaPedir, "010.000.0242.00", "200 mg", "INTRAVENOSA", "2")]
    public async Task Pedir_FarmaciaLoRecibe_MuestraElFolio(
        string folio, string paciente, string clave, string dosis, string via, string cantidad)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.MedicamentosDe(folio));
        Assert.Contains($"value=\"{folio}\"", antes);
        Assert.Contains($"<option value=\"{MedicamentosWebPrueba.AnestesiologoUuid}\">Anestesiólogo web</option>", antes);

        using var respuesta = await EnviarAsync(cliente, folio, clave, dosis, via, cantidad);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        var enviado = ModulosFalsos.DespachosFarmacia[paciente];
        var partida = Assert.Single(enviado.GetProperty("partidas").EnumerateArray());
        Assert.Equal(clave, partida.GetProperty("claveMedicamento").GetString());
        var folioDespacho = $"FAR-DSP-{enviado.GetProperty("folioReferencia").GetString()}";
        Assert.Contains($"Farmacia recibió el pedido de la cirugía {folio} con el folio {folioDespacho} (PREPARANDO).", html);
        Assert.Contains("Se envió sin las alergias validadas", html);
        Assert.Contains("En el recorrido sigue Cirugía segura, que hace: Enfermería quirúrgica.", html);
        Assert.Contains($"href=\"/Cirugias/Sangre?folio={folio}\">Siguiente paso: Sangre urgente</a>", html);
    }

    /// <summary>QX-22.2: sin medicamentos, con cantidad no mayor a 0 o sin folio, la página muestra el error y Farmacia no recibe nada.</summary>
    [Theory]
    [InlineData(MedicamentosWebPrueba.SinCambios, "", "", "", "", "El pedido necesita entre 1 y 50 medicamentos.")]
    [InlineData(MedicamentosWebPrueba.SinCambios, "010.000.0242.00", "200 mg", "INTRAVENOSA", "0", "La cantidad de cada medicamento debe ser mayor a 0 y no pasar de 9999.")]
    [InlineData("", "010.000.0242.00", "200 mg", "INTRAVENOSA", "2", "Falta el folio de la cirugía.")]
    public async Task Pedir_Invalido_MuestraElError(string folio, string clave, string dosis, string via, string cantidad, string error)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);

        using var respuesta = await EnviarAsync(cliente, folio, clave, dosis, via, cantidad);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await WebCliente.LeerAsync(respuesta);
        Assert.Contains(error, html);
        Assert.Equal(clave.Length > 0, html.Contains($"aria-label=\"Clave del medicamento 1\" value=\"{clave}\"", StringComparison.Ordinal));
        Assert.False(ModulosFalsos.DespachosFarmacia.ContainsKey(MedicamentosWebPrueba.PacienteSinCambios));
    }

    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task Pedir_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        using var respuesta = await EnviarAsync(cliente, MedicamentosWebPrueba.SinCambios, "010.000.0242.00", "200 mg", "INTRAVENOSA", "2");

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
        Assert.False(ModulosFalsos.DespachosFarmacia.ContainsKey(MedicamentosWebPrueba.PacienteSinCambios));
    }

    [Theory]
    [InlineData(MedicamentosWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia);

        using var respuesta = await cliente.PostAsync(Rutas.Medicamentos, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Pedido.FolioCirugia"] = folio,
            ["Pedido.AnestesiologoUuid"] = MedicamentosWebPrueba.AnestesiologoUuid,
            ["Pedido.Medicamentos[0].ClaveMedicamento"] = "010.000.0242.00",
            ["Pedido.Medicamentos[0].Dosis"] = "200 mg",
            ["Pedido.Medicamentos[0].ViaAdministracion"] = "INTRAVENOSA",
            ["Pedido.Medicamentos[0].Cantidad"] = "2",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.False(ModulosFalsos.DespachosFarmacia.ContainsKey(MedicamentosWebPrueba.PacienteSinCambios));
    }

    private static Task<HttpResponseMessage> EnviarAsync(
        HttpClient cliente, string folio, string clave, string dosis, string via, string cantidad) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.Medicamentos, Rutas.Medicamentos, new Dictionary<string, string>
        {
            ["Pedido.FolioCirugia"] = folio,
            ["Pedido.AnestesiologoUuid"] = MedicamentosWebPrueba.AnestesiologoUuid,
            ["Pedido.Medicamentos[0].ClaveMedicamento"] = clave,
            ["Pedido.Medicamentos[0].Dosis"] = dosis,
            ["Pedido.Medicamentos[0].ViaAdministracion"] = via,
            ["Pedido.Medicamentos[0].Cantidad"] = cantidad,
        });

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }
}
