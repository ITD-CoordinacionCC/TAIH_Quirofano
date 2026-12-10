using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Rutas = Quirofano.Web.Test.Helpers.Rutas;
using WebCliente = Quirofano.Web.Test.Helpers.WebCliente;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-12 desde la página de estudios de imagen.</summary>
public class ImagenPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>QX-12.1: el cirujano pide un estudio y lo ve con el folio de Imagenología.</summary>
    [Theory]
    [InlineData(ImagenWebPrueba.ParaPedir, "RADIOGRAFIA_PORTATIL", "Verificar posición del clavo")]
    public async Task Pedir_DesdeLaPagina_MuestraElEstudio(string folio, string estudio, string indicaciones)
    {
        using var cliente = await ClienteConSesionAsync();
        Assert.Contains(ImagenWebPrueba.NombreCirujano, await WebCliente.LeerPaginaAsync(cliente, Rutas.ImagenDe(folio)));

        using var respuesta = await PedirAsync(cliente, folio, estudio, indicaciones, ImagenWebPrueba.CirujanoUuid);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
        Assert.Contains($"Se pidió {estudio} para la cirugía {folio}; Imagenología dio el folio IMG-", html);
        Assert.Contains($"2026-12-10 02:00: {estudio}, folio IMG-", html);
        Assert.Contains($"({indicaciones})", html);
    }

    /// <summary>QX-12.1: sin estudio válido, sin indicaciones, sin cirujano o sin la cirugía, la página muestra el error y no se pide nada.</summary>
    [Theory]
    [InlineData("TOMOGRAFIA", "Control", ImagenWebPrueba.CirujanoUuid, "El estudio debe ser FLUOROSCOPIA o RADIOGRAFIA_PORTATIL.")]
    [InlineData("FLUOROSCOPIA", "", ImagenWebPrueba.CirujanoUuid, "Las indicaciones del estudio son obligatorias y no pueden pasar de 250 caracteres.")]
    [InlineData("FLUOROSCOPIA", "Control", "", "Falta el cirujano que pide el estudio.")]
    [InlineData(null, "Control", ImagenWebPrueba.CirujanoUuid, "Falta la cirugía.")]
    public async Task Pedir_Rechazado_MuestraElError(string? estudio, string indicaciones, string cirujano, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();
        var folio = ImagenWebPrueba.SinCambios;

        using var respuesta = await PedirAsync(cliente, estudio is null ? "" : folio, estudio ?? "FLUOROSCOPIA", indicaciones, cirujano, folio);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("folio IMG-", await WebCliente.LeerPaginaAsync(cliente, Rutas.ImagenDe(folio)));
    }

    /// <summary>QX-12.2: la página confirma con Imagenología si recibió el estudio y si es el que se pidió.</summary>
    [Theory]
    [InlineData(ImagenWebPrueba.FolioCoincide, "Imagenología recibió " + ImagenWebPrueba.FolioCoincide + ": FLUOROSCOPIA, estado PROGRAMADA.")]
    [InlineData(ImagenWebPrueba.FolioNoCoincide, "Imagenología tiene " + ImagenWebPrueba.FolioNoCoincide + " como RADIOGRAFIA_PORTATIL, pero se pidió FLUOROSCOPIA.")]
    [InlineData("IMG-T-OTRO", "El estudio IMG-T-OTRO no se pidió para la cirugía " + ImagenWebPrueba.ConEstudios + ".")]
    public async Task Confirmar_DesdeLaPagina_MuestraLoQueTieneImagenologia(string folioImagenologia, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.ConfirmarImagen(ImagenWebPrueba.ConEstudios, folioImagenologia));

        Assert.Contains(mensajeEsperado, html);
        Assert.Contains("Confirmar con Imagenología", html);
    }

    /// <summary>Sin folio solo se ve la búsqueda; con uno que no existe, el error; terminada, el aviso.</summary>
    [Theory]
    [InlineData(Rutas.Imagen, null)]
    [InlineData(Rutas.Imagen + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Imagen + "?folio=QX-W-9999&confirmar=IMG-T-OTRO", "La cirugía QX-W-9999 no existe.")]
    [InlineData(Rutas.Imagen + "?folio=" + ImagenWebPrueba.Terminada, "Los estudios se piden con la cirugía en preparación o en curso.")]
    public async Task Buscar_SinFolioNoExisteOTerminada(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync();

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Pedir a Imagenología", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo el cirujano pide estudios: a la circulante la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante)]
    public async Task Imagen_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);

        var html = await WebCliente.LeerPaginaAsync(cliente, Rutas.ImagenDe(ImagenWebPrueba.SinCambios));

        Assert.Contains("Tu rol no tiene permiso para esta acción.", html);
        Assert.DoesNotContain("Pedir a Imagenología", html);
    }

    /// <summary>El formulario del estudio exige el token antifalsificación.</summary>
    [Theory]
    [InlineData(ImagenWebPrueba.SinCambios)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string folio)
    {
        using var cliente = await ClienteConSesionAsync();

        using var respuesta = await cliente.PostAsync(Rutas.Imagen, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Estudio.FolioCirugia"] = folio,
            ["Estudio.Estudio"] = "FLUOROSCOPIA",
            ["Estudio.Indicaciones"] = "Control",
            ["Estudio.CirujanoUuid"] = ImagenWebPrueba.CirujanoUuid,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.DoesNotContain("folio IMG-", await WebCliente.LeerPaginaAsync(cliente, Rutas.ImagenDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario = CuentasWebPrueba.Imagen, string secreto = CuentasWebPrueba.SecretoImagen)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    /// <summary>El token se toma de la página de <paramref name="folioPagina"/>, o de la de <paramref name="folio"/>.</summary>
    private static Task<HttpResponseMessage> PedirAsync(
        HttpClient cliente, string folio, string estudio, string indicaciones, string cirujano, string? folioPagina = null) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.ImagenDe(folioPagina ?? folio), Rutas.Imagen, new Dictionary<string, string>
        {
            ["Estudio.FolioCirugia"] = folio,
            ["Estudio.Estudio"] = estudio,
            ["Estudio.Indicaciones"] = indicaciones,
            ["Estudio.CirujanoUuid"] = cirujano,
        });
}
