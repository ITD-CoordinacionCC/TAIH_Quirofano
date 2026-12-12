using Quirofano.Api.Test.Helpers;
using System.Net;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>QX-07 desde la página de cirugía segura.</summary>
public class CirugiaSeguraPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    private static readonly Dictionary<string, List<string>> Puntos = new()
    {
        ["ENTRADA"] =
        [
            "IDENTIDAD_CONFIRMADA", "SITIO_MARCADO", "CONSENTIMIENTO_CONFIRMADO", "EQUIPO_ANESTESIA_VERIFICADO",
            "PULSIOXIMETRO_FUNCIONANDO", "ALERGIAS_REVISADAS", "VIA_AEREA_EVALUADA", "RIESGO_HEMORRAGIA_EVALUADO",
        ],
        ["PAUSA_QUIRURGICA"] =
        [
            "EQUIPO_PRESENTADO", "PACIENTE_SITIO_PROCEDIMIENTO_CONFIRMADOS", "PROFILAXIS_ANTIBIOTICA_REVISADA",
            "EVENTOS_CRITICOS_REVISADOS", "IMAGENES_REVISADAS",
        ],
        ["SALIDA"] =
        [
            "PROCEDIMIENTO_REGISTRADO", "CUENTA_GASAS_INSTRUMENTAL_CONFIRMADA", "MUESTRAS_ETIQUETADAS",
            "PROBLEMAS_EQUIPO_REVISADOS", "RECUPERACION_REVISADA",
        ],
    };

    /// <summary>QX-07.1: la circulante marca los puntos de cada fase y las registra en orden; la pausa pasa la cirugía a en curso.</summary>
    [Theory]
    [InlineData(CirugiaSeguraWebPrueba.ParaFases)]
    public async Task RegistrarFases_DesdeLaPagina_QuedanEnOrden(string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var antes = await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio));
        Assert.Contains($"{folio} · EN_PREPARACION", antes);
        Assert.Contains("Registrar ENTRADA", antes);

        foreach (var fase in Puntos.Keys)
        {
            using var respuesta = await RegistrarFaseAsync(cliente, folio, fase, Puntos[fase]);

            Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
            var html = await WebCliente.LeerPaginaAsync(cliente, respuesta.Headers.Location!.OriginalString);
            Assert.Contains($"Se registró la fase {fase} de la cirugía {folio}.", html);
        }

        var despues = await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio));
        Assert.Contains($"{folio} · EN_CURSO", despues);
        Assert.DoesNotContain("Registrar fase", despues);
        Assert.DoesNotContain("Pendiente", despues);
        Assert.Contains($"{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)} · 2026-12-10 02:00", despues);
    }

    /// <summary>
    /// QX-07.2 y QX-07.1: una fase fuera de orden o sin todos sus puntos no se registra; la página
    /// muestra el error de la API.
    /// </summary>
    [Theory]
    [InlineData("PAUSA_QUIRURGICA", 0, "No se puede registrar PAUSA_QUIRURGICA sin registrar antes ENTRADA.")]
    [InlineData("ENTRADA", 2, "La fase ENTRADA no está completa; faltan por confirmar: VIA_AEREA_EVALUADA, RIESGO_HEMORRAGIA_EVALUADO.")]
    public async Task RegistrarFase_Rechazada_MuestraElError(string fase, int puntosOmitidos, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var folio = CirugiaSeguraWebPrueba.SinCambios;

        using var respuesta = await RegistrarFaseAsync(cliente, folio, fase, Puntos[fase].SkipLast(puntosOmitidos).ToList());

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("Registrada", await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio)));
    }

    /// <summary>
    /// QX-07.5 y QX-07.6: con una gasa faltante la cirugía no se termina; con el recuento correcto,
    /// incluido el instrumental no utilizado, sí.
    /// </summary>
    [Theory]
    [InlineData(CirugiaSeguraWebPrueba.ParaTerminar)]
    public async Task ContarYTerminar_DesdeLaPagina(string folio)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        using var incorrecto = await RegistrarConteoAsync(cliente, folio, "20", "19", "30", "30", "4");
        var conCuentaIncorrecta = await WebCliente.LeerPaginaAsync(cliente, incorrecto.Headers.Location!.OriginalString);
        using var rechazo = await TerminarAsync(cliente, folio);
        var mensajeRechazo = await WebCliente.LeerAsync(rechazo);
        using var correcto = await RegistrarConteoAsync(cliente, folio, "20", "20", "30", "30", "4");
        var conCuentaCorrecta = await WebCliente.LeerPaginaAsync(cliente, correcto.Headers.Location!.OriginalString);
        using var terminacion = await TerminarAsync(cliente, folio);

        Assert.Contains($"Se registró el conteo de la cirugía {folio}; la cuenta no coincide.", conCuentaIncorrecta);
        Assert.Contains("gasas 19 de 20", conCuentaIncorrecta);
        Assert.Contains($"La cirugía {folio} no se puede terminar: falta el conteo o la cuenta de gasas e instrumental no coincide.", mensajeRechazo);
        Assert.Contains($"Se registró el conteo de la cirugía {folio}; la cuenta es correcta.", conCuentaCorrecta);
        Assert.Contains("(4 sin utilizar)", conCuentaCorrecta);
        Assert.Equal(HttpStatusCode.Redirect, terminacion.StatusCode);
        var final = await WebCliente.LeerPaginaAsync(cliente, terminacion.Headers.Location!.OriginalString);
        Assert.Contains($"Se terminó la cirugía {folio}.", final);
        Assert.Contains($"{folio} · TERMINADA", final);
    }

    /// <summary>Un conteo incompleto o fuera de rango no llega a la API: la página muestra la validación.</summary>
    [Theory]
    [InlineData("", "Gasas entregadas es obligatorio.")]
    [InlineData("1001", "Gasas entregadas debe estar entre 0 y 1000.")]
    public async Task RegistrarConteo_Invalido_MuestraLaValidacion(string gasasEntregadas, string mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var folio = CirugiaSeguraWebPrueba.SinCambios;

        using var respuesta = await RegistrarConteoAsync(cliente, folio, gasasEntregadas, "10", "5", "5", "0");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains(mensajeEsperado, await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("Último conteo", await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio)));
    }

    /// <summary>Sin folio solo se ve la búsqueda; con un folio que no existe, el error de la API.</summary>
    [Theory]
    [InlineData(Rutas.CirugiaSegura, null)]
    [InlineData(Rutas.CirugiaSegura + "?folio=QX-W-9999", "La cirugía QX-W-9999 no existe.")]
    public async Task Buscar_SinFolioONoExiste(string ruta, string? mensajeEsperado)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);

        var html = await WebCliente.LeerPaginaAsync(cliente, ruta);

        Assert.Contains("Folio de la cirugía", html);
        Assert.DoesNotContain("Terminar cirugía", html);
        if (mensajeEsperado is not null)
        {
            Assert.Contains(mensajeEsperado, html);
        }
    }

    /// <summary>Solo enfermería quirúrgica aplica la cirugía segura: al jefe la página le muestra el rechazo de la API.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe)]
    public async Task CirugiaSegura_RolSinPermiso_MuestraElRechazo(string usuario, string secreto)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        var folio = CirugiaSeguraWebPrueba.SinCambios;

        using var respuesta = await TerminarAsync(cliente, folio);

        Assert.Contains("Tu rol no tiene permiso para esta acción.", await WebCliente.LeerAsync(respuesta));
        Assert.DoesNotContain("Terminar cirugía", await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio)));
    }

    /// <summary>Los formularios de fase, conteo y terminación exigen el token antifalsificación.</summary>
    [Theory]
    [InlineData(Rutas.RegistrarFase)]
    [InlineData(Rutas.RegistrarConteo)]
    [InlineData(Rutas.Terminar)]
    public async Task Formulario_SinTokenAntifalsificacion_Responde400(string ruta)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante);
        var folio = CirugiaSeguraWebPrueba.SinCambios;

        using var respuesta = await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Fase.FolioCirugia"] = folio,
            ["Fase.Fase"] = "ENTRADA",
            ["Conteo.FolioCirugia"] = folio,
            ["folioCirugia"] = folio,
        }));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains($"{folio} · EN_PREPARACION", await WebCliente.LeerPaginaAsync(cliente, Rutas.CirugiaSeguraDe(folio)));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    /// <summary>Los puntos marcados van como Fase.Puntos[i], igual que las casillas del formulario.</summary>
    private static Task<HttpResponseMessage> RegistrarFaseAsync(HttpClient cliente, string folio, string fase, List<string> puntos)
    {
        var campos = new Dictionary<string, string> { ["Fase.FolioCirugia"] = folio, ["Fase.Fase"] = fase };
        for (var i = 0; i < puntos.Count; i++)
        {
            campos[$"Fase.Puntos[{i}]"] = puntos[i];
        }

        return WebCliente.EnviarFormularioAsync(cliente, Rutas.CirugiaSeguraDe(folio), Rutas.RegistrarFase, campos);
    }

    private static Task<HttpResponseMessage> RegistrarConteoAsync(
        HttpClient cliente, string folio, string gasasEntregadas, string gasasContadas, string instrumentalEntregado,
        string instrumentalContado, string instrumentalNoUtilizado) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.CirugiaSeguraDe(folio), Rutas.RegistrarConteo, new Dictionary<string, string>
        {
            ["Conteo.FolioCirugia"] = folio,
            ["Conteo.GasasEntregadas"] = gasasEntregadas,
            ["Conteo.GasasContadas"] = gasasContadas,
            ["Conteo.InstrumentalEntregado"] = instrumentalEntregado,
            ["Conteo.InstrumentalContado"] = instrumentalContado,
            ["Conteo.InstrumentalNoUtilizado"] = instrumentalNoUtilizado,
        });

    private static Task<HttpResponseMessage> TerminarAsync(HttpClient cliente, string folio) =>
        WebCliente.EnviarFormularioAsync(cliente, Rutas.CirugiaSeguraDe(folio), Rutas.Terminar, new Dictionary<string, string>
        {
            ["folioCirugia"] = folio,
        });
}
