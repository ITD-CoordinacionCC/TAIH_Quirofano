using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Solicitudes;

/// <summary>
/// ViewModel de las solicitudes pendientes: el jefe o el cirujano rechazan una con su motivo
/// (QX-02.5) y el cirujano la programa en una sala (QX-03). La lista llega ordenada por prioridad
/// (QX-21.1); al programar una emergencia, el mensaje dice qué cirugías se recorrieron (QX-21.2).
/// </summary>
public class IndexModel(SolicitudesService solicitudes, SalasService salas, CirugiasService cirugias) : PageModel
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";

    public List<SolicitudModel> Pendientes { get; private set; } = [];

    public List<SalaModel> Salas { get; private set; } = [];

    public List<string> Errores { get; private set; } = [];

    public RechazoSolicitudForm Rechazo { get; private set; } = new();

    public ProgramacionForm Programacion { get; private set; } = new();

    [TempData]
    public string? Mensaje { get; set; }

    /// <summary>Folio de la cirugía recién programada, para abrir el siguiente paso con él.</summary>
    [TempData]
    public string? FolioProgramado { get; set; }

    /// <summary>La ficha de la cirugía recién programada.</summary>
    private FichaCirugiaModel? Ficha { get; set; }

    public AvisoExito? Aviso => Mensaje is null
        ? null
        : new AvisoExito(Mensaje, FolioProgramado, Ficha is null ? null : new GuiaCirugia(Ficha, User));

    /// <summary>Solo el cirujano ve el formulario de programación; la API lo vuelve a revisar.</summary>
    public bool PuedeProgramar => User.IsInRole(Constantes.RolCirujano);

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        await CargarAsync(cancelacion);
        if (FolioProgramado is { } folio)
        {
            Ficha = (await cirugias.ConsultarFichaAsync(folio, cancelacion)).Valor;
        }
    }

    public async Task<IActionResult> OnPostRechazarAsync(
        [Bind(Prefix = nameof(Rechazo))] RechazoSolicitudForm rechazo, CancellationToken cancelacion)
    {
        Rechazo = rechazo;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await solicitudes.RechazarAsync(rechazo, cancelacion);
        return await ResponderAsync(resultado.Errores, $"Se rechazó la solicitud {rechazo.FolioSolicitud}.", cancelacion);
    }

    public async Task<IActionResult> OnPostProgramarAsync(
        [Bind(Prefix = nameof(Programacion))] ProgramacionForm programacion, CancellationToken cancelacion)
    {
        Programacion = programacion;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await solicitudes.ProgramarAsync(programacion, cancelacion);
        FolioProgramado = resultado.Valor?.FolioCirugia;
        var mensaje = resultado.Valor is { } cirugia ? Programada(cirugia, programacion.ClaveSala) : string.Empty;
        return await ResponderAsync(resultado.Errores, mensaje, cancelacion);
    }

    /// <summary>
    /// "Se programó la cirugía ... en SALA-02 ...". Si la emergencia pasó a otra sala porque la
    /// elegida estaba ocupada, lo dice; si recorrió cirugías, dice cuáles y a qué hora.
    /// </summary>
    private static string Programada(CirugiaModel cirugia, string? salaElegida)
    {
        var mensaje = $"Se programó la cirugía {cirugia.FolioCirugia} en {cirugia.ClaveSala}, de {Hora(cirugia.InicioProgramado)} a {Hora(cirugia.FinProgramado)}.";
        if (cirugia.ClaveSala != salaElegida)
        {
            mensaje = $"{mensaje} La sala {salaElegida} estaba ocupada y la emergencia quedó en una sala libre.";
        }

        var retrasadas = string.Join(", ", cirugia.Retrasadas.Select(r => $"{r.FolioCirugia} a {Hora(r.InicioProgramado)}"));
        return cirugia.Retrasadas.Count == 0 ? mensaje : $"{mensaje} Se recorrieron por la emergencia: {retrasadas}.";
    }

    private static string Hora(DateTime hora) => hora.ToString(FormatoHora, CultureInfo.InvariantCulture);

    /// <summary>Con éxito vuelve a la lista con un mensaje; con error, muestra los mensajes de la API.</summary>
    private async Task<IActionResult> ResponderAsync(List<string> errores, string mensaje, CancellationToken cancelacion)
    {
        if (errores.Count == 0)
        {
            Mensaje = mensaje;
            return RedirectToPage();
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, errores);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        var resultado = await solicitudes.ConsultarPendientesAsync(cancelacion);
        Pendientes = resultado.Valor ?? [];
        Errores = resultado.Errores;
        if (PuedeProgramar)
        {
            Salas = (await salas.ConsultarAsync(cancelacion)).Valor ?? [];
        }
    }
}
