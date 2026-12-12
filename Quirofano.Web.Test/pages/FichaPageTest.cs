using System.Net;
using System.Text.RegularExpressions;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.config;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.pages;

/// <summary>
/// QX-19: la ficha de una cirugía, con el siguiente paso según su estado real y lo que le falta, y el
/// estado siempre visible en las páginas de la cirugía.
/// </summary>
public partial class FichaPageTest(QuirofanoWebFactory factory) : IClassFixture<QuirofanoWebFactory>
{
    /// <summary>Si el siguiente paso es del usuario, hay un botón a esa página con el folio.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, GuiaWebPrueba.SinEquipo, Rutas.Equipo, "Asignar el equipo")]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, GuiaWebPrueba.SinEncargado, Rutas.Verificacion, "Asignar al encargado de la verificación")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.PorVerificar, Rutas.Verificacion, "Verificación preoperatoria")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinEntrada, Rutas.CirugiaSegura, "Fase de entrada")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinPausa, Rutas.CirugiaSegura, "Pausa quirúrgica")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinConteo, Rutas.CirugiaSegura, "Conteo de gasas e instrumental")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinSalida, Rutas.CirugiaSegura, "Fase de salida")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinTerminar, Rutas.CirugiaSegura, "Terminar la cirugía")]
    [InlineData(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano, GuiaWebPrueba.SinNota, Rutas.Nota, "Nota postoperatoria")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinEntrega, Rutas.Entrega, "Entrega a recuperación")]
    public async Task SiguientePaso_DeSuRol_TieneBoton(string usuario, string secreto, string folio, string pagina, string paso)
    {
        var html = await LeerFichaAsync(usuario, secreto, folio);

        Assert.Contains($"href=\"{pagina}?folio={folio}\">Siguiente paso: {paso}</a>", html);
        Assert.DoesNotContain("Sigue: ", html);
    }

    /// <summary>Si el paso es de otro, no hay botón: solo se dice qué sigue, sin quién lo hace ni la cuenta del encargado.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinEquipo, "Asignar el equipo")]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, GuiaWebPrueba.PorVerificar, "Verificación preoperatoria")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.SinEntrada, "Fase de entrada")]
    [InlineData(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, GuiaWebPrueba.SinNota, "Nota postoperatoria")]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, GuiaWebPrueba.SinEntrega, "Entrega a recuperación")]
    public async Task SiguientePaso_DeOtroRol_SoloAvisa(string usuario, string secreto, string folio, string paso)
    {
        var html = await LeerFichaAsync(usuario, secreto, folio);

        Assert.Contains($"Sigue: {paso}.</div>", html);
        Assert.DoesNotContain("Siguiente paso:", html);
        Assert.DoesNotContain("Lo hace", html);
        Assert.DoesNotContain($"({CuentasWebPrueba.Circulante})", html);
    }

    /// <summary>Suspendida, cancelada o completa: no hay siguiente paso.</summary>
    [Theory]
    [InlineData(GuiaWebPrueba.Suspendida, "La cirugía está <strong>SUSPENDIDA</strong>, motivo: Falta de personal. No tiene siguiente paso.")]
    [InlineData(GuiaWebPrueba.Cancelada, "La cirugía está <strong>CANCELADA</strong>, motivo: Decisión médica. No tiene siguiente paso.")]
    [InlineData(GuiaWebPrueba.SuspendidaNoApta, "La cirugía está <strong>SUSPENDIDA</strong>, motivo: Verificación preoperatoria no apta. No tiene siguiente paso.")]
    [InlineData(GuiaWebPrueba.Completa, "Recorrido terminado: la cirugía tiene su nota y su entrega.")]
    public async Task SinSiguientePaso_DiceElEstado(string folio, string aviso)
    {
        var html = await LeerFichaAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, folio);

        Assert.Contains(aviso, html);
        Assert.DoesNotContain("Puntos no cumplidos", html);
        Assert.DoesNotContain("ALERGIAS_REVISADAS", html);
        Assert.DoesNotContain("Siguiente paso:", html);
        Assert.DoesNotContain("Sigue: ", html);
    }

    /// <summary>"También puedes ahora": las acciones opcionales que permiten el estado y el rol.</summary>
    [Theory]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.PorVerificar, "Incidencias")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.ProgramadaApta, "Medicamentos,Incidencias")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.SinEntrada, "Medicamentos,Incidencias")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.SinConteo, "Medicamentos,Sangre urgente,Registro anestésico,Incidencias")]
    [InlineData(CuentasWebPrueba.Anestesia, CuentasWebPrueba.SecretoAnestesia, GuiaWebPrueba.SinSalida, "Medicamentos,Sangre urgente,Incidencias")]
    [InlineData(CuentasWebPrueba.Cirujano, CuentasWebPrueba.SecretoCirujano, GuiaWebPrueba.SinConteo, "Estudios de imagen,Incidencias")]
    [InlineData(CuentasWebPrueba.Circulante, CuentasWebPrueba.SecretoCirculante, GuiaWebPrueba.SinNota, "Consumos,Incidencias")]
    [InlineData(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, GuiaWebPrueba.SinConteo, "")]
    public async Task AccionesOpcionales_SegunEstadoYRol(string usuario, string secreto, string folio, string acciones)
    {
        var html = await LeerFichaAsync(usuario, secreto, folio);

        Assert.Equal(acciones, string.Join(',', Opcional().Matches(html).Select(m => m.Groups[1].Value)));
    }

    /// <summary>La ficha muestra los datos, los pasos y los folios de otros módulos que ya existan.</summary>
    [Theory]
    [InlineData(GuiaWebPrueba.SinEquipo, "Sin folio todavía|Sin folio todavía|Sin folio todavía|Sin folio todavía|Sin folio todavía", "Siguiente,Pendiente")]
    [InlineData(GuiaWebPrueba.SinSalida, "PH-RES-7208|FAR-DES-7208|IMG-7208|BS-WEB-7208|Sin folio todavía", "Hecho,Hecho,Hecho,Hecho,Hecho,Hecho,Siguiente,Pendiente")]
    [InlineData(GuiaWebPrueba.Completa, "Sin folio todavía|Sin folio todavía|Sin folio todavía|Sin folio todavía|PH-ING-7212", "Hecho,Hecho,Hecho,Hecho,Hecho,Hecho,Hecho,Hecho,Hecho,Hecho")]
    public async Task Ficha_PasosYFolios(string folio, string folios, string primerosPasos)
    {
        var html = await LeerFichaAsync(CuentasWebPrueba.Limpieza, CuentasWebPrueba.SecretoLimpieza, folio);

        Assert.Contains(GuiaWebPrueba.Sala, html);
        Assert.DoesNotContain(">Ficha de la cirugía</a>", html);
        Assert.Contains("Apendicectomía (ELECTIVA)", html);
        Assert.Contains($"QX-SOL-{folio} · CE REF-{folio}", html);
        var externos = DatoExterno().Matches(html[html.IndexOf("Folios de otros módulos", StringComparison.Ordinal)..])
            .Select(m => m.Groups[1].Value.Trim()).Skip(1);
        Assert.Equal(folios, string.Join('|', externos));
        var pasos = Situacion().Matches(html).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(10, pasos.Count);
        Assert.DoesNotContain("Lo hace", html);
        Assert.StartsWith(primerosPasos, string.Join(',', pasos));
        // La limpieza ve la ficha, pero ningún enlace a las pantallas que no son de su rol.
        Assert.DoesNotContain("href=\"/Cirugias/CirugiaSegura?", html);
    }

    /// <summary>Cada página de la cirugía muestra arriba su folio, sala, horario y estado con color.</summary>
    [Theory]
    [InlineData(Rutas.Equipo, GuiaWebPrueba.SinEquipo, "primary", "PROGRAMADA", "2027-03-02 08:00 a 09:00")]
    [InlineData(Rutas.CirugiaSegura, GuiaWebPrueba.SinPausa, "info", "EN_PREPARACION", "2027-03-07 08:00 a 09:00")]
    [InlineData(Rutas.Imagen, GuiaWebPrueba.SinConteo, "warning", "EN_CURSO", "2027-03-08 08:00 a 09:00")]
    [InlineData(Rutas.Nota, GuiaWebPrueba.SinNota, "success", "TERMINADA", "2027-03-11 08:00 a 09:00")]
    [InlineData(Rutas.ProgramacionCirugia, GuiaWebPrueba.Cancelada, "danger", "CANCELADA", "2027-03-15 08:00 a 09:00")]
    public async Task PaginaDeCirugia_MuestraElEstadoArriba(string ruta, string folio, string color, string estado, string horario)
    {
        using var cliente = await ClienteConSesionAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe);

        var html = await WebCliente.LeerPaginaAsync(cliente, $"{ruta}?folio={folio}");

        Assert.Contains($"<strong>{folio}</strong>", html);
        Assert.Contains($"<span>{horario}</span>", html);
        Assert.Contains($"<span class=\"badge text-bg-{color}\">{estado}</span>", html);
        Assert.Contains($"href=\"/Cirugias/Ficha?folio={folio}\">Ficha de la cirugía</a>", html);
    }

    [Theory]
    [InlineData("QX-2026-999999")]
    public async Task Ficha_FolioInexistente_MuestraElError(string folio)
    {
        var html = await LeerFichaAsync(CuentasWebPrueba.Jefe, CuentasWebPrueba.SecretoJefe, folio);

        Assert.Contains("class=\"alert alert-danger\" role=\"alert\"", html);
        Assert.DoesNotContain("Folios de otros módulos", html);
    }

    private async Task<string> LeerFichaAsync(string usuario, string secreto, string folio)
    {
        using var cliente = await ClienteConSesionAsync(usuario, secreto);
        return await WebCliente.LeerPaginaAsync(cliente, Rutas.FichaDe(folio));
    }

    private async Task<HttpClient> ClienteConSesionAsync(string usuario, string secreto)
    {
        var cliente = factory.CrearCliente();
        using var login = await WebCliente.IniciarSesionAsync(cliente, usuario, secreto);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return cliente;
    }

    [GeneratedRegex("<a class=\"btn btn-outline-secondary btn-sm ms-1 mb-1\"[^>]*>([^<]+)</a>")]
    private static partial Regex Opcional();

    [GeneratedRegex("<dd class=\"col-sm-9\">([^<]*)</dd>")]
    private static partial Regex DatoExterno();

    [GeneratedRegex("<span class=\"badge text-bg-[a-z]+ ms-2\">(Hecho|Siguiente|Pendiente)</span>")]
    private static partial Regex Situacion();
}
