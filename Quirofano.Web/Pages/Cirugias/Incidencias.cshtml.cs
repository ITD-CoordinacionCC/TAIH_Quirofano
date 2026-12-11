using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel de las incidencias (QX-14): el equipo quirúrgico registra lo que pasó en una cirugía.</summary>
public class IncidenciasPageModel(CirugiasService cirugias) : PageModel
{
    public IncidenciaForm Incidencia { get; private set; } = new();

    public List<string> Tipos => Constantes.TiposIncidencia;

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    /// <param name="folio">Folio de la cirugía con que se abre el formulario, si llega en el query string.</param>
    public void OnGet(string? folio) => Incidencia.FolioCirugia = folio;

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Incidencia))] IncidenciaForm incidencia, CancellationToken cancelacion)
    {
        Incidencia = incidencia;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await cirugias.RegistrarIncidenciaAsync(incidencia, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"Se registró la incidencia de la cirugía {registrada.FolioCirugia}; folio en Expediente {registrada.FolioDocumento}.";
            return RedirectToPage(new { folio = registrada.FolioCirugia });
        }

        Errores = resultado.Errores;
        return Page();
    }
}
