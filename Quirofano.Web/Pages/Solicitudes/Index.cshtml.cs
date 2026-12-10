using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Solicitudes;

/// <summary>ViewModel de las solicitudes pendientes: el jefe o el cirujano rechazan una con su motivo (QX-02.5).</summary>
public class IndexModel(SolicitudesService solicitudes) : PageModel
{
    public List<SolicitudModel> Pendientes { get; private set; } = [];

    public List<string> Errores { get; private set; } = [];

    public RechazoSolicitudForm Rechazo { get; private set; } = new();

    [TempData]
    public string? Mensaje { get; set; }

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
        if (resultado.EsExitoso)
        {
            Mensaje = $"Se rechazó la solicitud {rechazo.FolioSolicitud}.";
            return RedirectToPage();
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        var resultado = await solicitudes.ConsultarPendientesAsync(cancelacion);
        Pendientes = resultado.Valor ?? [];
        Errores = resultado.Errores;
    }
}
