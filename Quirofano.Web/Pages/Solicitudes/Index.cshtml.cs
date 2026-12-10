using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Solicitudes;

/// <summary>
/// ViewModel de las solicitudes pendientes: el jefe o el cirujano rechazan una con su motivo
/// (QX-02.5) y el cirujano la programa en una sala (QX-03).
/// </summary>
public class IndexModel(SolicitudesService solicitudes, SalasService salas) : PageModel
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";

    public List<SolicitudModel> Pendientes { get; private set; } = [];

    public List<SalaModel> Salas { get; private set; } = [];

    public List<string> Errores { get; private set; } = [];

    public RechazoSolicitudForm Rechazo { get; private set; } = new();

    public ProgramacionForm Programacion { get; private set; } = new();

    [TempData]
    public string? Mensaje { get; set; }

    /// <summary>Solo el cirujano ve el formulario de programación; la API lo vuelve a revisar.</summary>
    public bool PuedeProgramar => User.IsInRole(Constantes.RolCirujano);

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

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
        var cirugia = resultado.Valor;
        var mensaje = cirugia is null
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture,
                $"Se programó la cirugía {cirugia.FolioCirugia} en {cirugia.ClaveSala}, de {cirugia.InicioProgramado.ToString(FormatoHora, CultureInfo.InvariantCulture)} a {cirugia.FinProgramado.ToString(FormatoHora, CultureInfo.InvariantCulture)}.");
        return await ResponderAsync(resultado.Errores, mensaje, cancelacion);
    }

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
