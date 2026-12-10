using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-10 desde la página de consumos.</summary>
public class ConsumosPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-10.1: la circulante registra material o una unidad de sangre y lo ve en la lista.</summary>
    [Theory]
    [InlineData(ConsumosWebPrueba.Material, "MATERIAL", "ALM-GASA-10X10", "20", "", "", "20 de ALM-GASA-10X10 (Almacén: ALM-CON-")]
    [InlineData(ConsumosWebPrueba.Sangre, "SANGRE", "", "", "ENT-W-0001", "0193a5b0-0000-7000-8000-00000000a1ff",
        "la unidad 0193a5b0-0000-7000-8000-00000000a1ff de la entrega ENT-W-0001")]
    public async Task Registrar_DesdeLaPagina_MuestraElConsumo(
        string folio, string tipo, string claveArticulo, string cantidad, string folioEntrega, string unidadUid, string detalle)
    {
        using var cliente = await ClienteConSesionAsync();
        Assert.Contains(ConsumosWebPrueba.NombreCirculante, await WebCliente.LeerPaginaAsync(cliente, Rutas.ConsumosDe(folio)));

        using var respuesta = await RegistrarAsync(cliente, folio, new Dictionary<string, string>
        {
            ["Consumo.Tipo"] = tipo,
            ["Consumo.ClaveArticulo"] = claveArticulo,
            ["Consumo.Cantidad"] = cantidad,
            ["Consumo.FolioEntrega"] = folioEntrega,
            ["Consumo.UnidadUid"] = unidadUid,
        });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se registró el consumo de {detalle}", html);
        Assert.Contains($"2026-12-10 02:00 · {tipo}: {detalle}", html);
    }

    /// <summary>QX-10.1: sin los datos del tipo, con un artículo que no existe o sin la cirugía, la página muestra el error y no registra nada.</summary>
    [Theory]
    [InlineData("MEDICAMENTO", "", "1", ConsumosWebPrueba.CirculanteUuid, "El medicamento es obligatorio y no puede pasar de 100 caracteres.")]
    [InlineData("MATERIAL", "ALM-NO-EXISTE", "1", ConsumosWebPrueba.CirculanteUuid, "El artículo ALM-NO-EXISTE no existe en Almacén.")]
    [InlineData("MATERIAL", "ALM-GASA-10X10", "1", "", "Falta la circulante que registra el consumo.")]
    [InlineData(null, "ALM-GASA-10X10", "1", ConsumosWebPrueba.CirculanteUuid, "Falta la cirugía.")]
    public async Task Registrar_Rechazado_MuestraElError(string? tipo, string claveArticulo, string cantidad, string circulante, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = ConsumosWebPrueba.SinCambios;

        using var respuesta = await RegistrarAsync(
            cliente,
            tipo is null ? "" : folio,
            new Dictionary<string, string>
            {
                ["Consumo.Tipo"] = tipo ?? "MATERIAL",
                ["Consumo.ClaveArticulo"] = claveArticulo,
                ["Consumo.Cantidad"] = cantidad,
                ["Consumo.CirculanteUuid"] = circulante,
            },
            folio);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("2026-12-10 02:00 ·", await WebCliente.LeerPaginaAsync(cliente, Rutas.ConsumosDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con uno que no existe, el error; en preparación, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.Consumos, null)]
    [InlineData(Rutas.Consumos + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Consumos + "?folio=" + ConsumosWebPrueba.EnPreparacion, "Los consumos se registran con la cirugía en curso o terminada.")]
    public async Task Buscar_SinFolioNoExisteOEnPreparacion(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Registrar consumo", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo enfermería registra consumos: al cirujano la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Imagen, CuentasWebPrueba.SecretoImagen)]
    public async Task Consumos_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.ConsumosDe(ConsumosWebPrueba.SinCambios));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.DoesNotContain("Registrar consumo", html);
    }

    /// <summary>El formulario del consumo exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(ConsumosWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Consumos, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Consumo.FolioCirugia"] = folio,
            ["Consumo.Tipo"] = "MEDICAMENTO",
            ["Consumo.Descripcion"] = "Cefazolina",
            ["Consumo.Cantidad"] = "1",
            ["Consumo.CirculanteUuid"] = ConsumosWebPrueba.CirculanteUuid,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("2026-12-10 02:00 ·", await WebCliente.LeerPaginaAsync(cliente, Rutas.ConsumosDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario = CuentasWebPrueba.Consumos, string secreto = CuentasWebPrueba.SecretoConsumos)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    /// <summary>El token se toma de la página de <paramref name="folioPagina"/>, o de la de <paramref name="folio"/>. Sin circulante, va la del equipo.</summary>
    private static Task<HttpResponseMessage> RegistrarAsync(
        HttpClient cliente, string folio, Dictionary<string, string> campos, string? folioPagina = null)
    {
        campos["Consumo.FolioCirugia"] = folio;
        campos.TryAdd("Consumo.CirculanteUuid", ConsumosWebPrueba.CirculanteUuid);
        return WebCliente.EnviarFormularioAsync(cliente, Rutas.ConsumosDe(folioPagina ?? folio), Rutas.Consumos, campos);
    }
}
