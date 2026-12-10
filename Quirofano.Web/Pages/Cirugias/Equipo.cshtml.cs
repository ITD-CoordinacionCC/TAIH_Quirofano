using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel del equipo quirúrgico (QX-05): el jefe busca la cirugía por folio y asigna a cada persona con su rol.</summary>
public class EquipoModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    /// <summary>El equipo asignado; null si no hay cirugía que mostrar.</summary>
    public List<IntegranteEquipoModel>? Integrantes { get; private set; }

    public IntegranteForm Integrante { get; private set; } = new();

    public List<string> Roles => Constantes.RolesEquipo;

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsignarAsync(
        [Bind(Prefix = nameof(Integrante))] IntegranteForm integrante, CancellationToken cancelacion)
    {
        Folio = integrante.FolioCirugia;
        Integrante = integrante;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.AsignarAsync(integrante, cancelacion);
        if (resultado.Valor is { } asignado)
        {
            Mensaje = $"Se asignó a {asignado.NombreCompleto} como {asignado.Rol} en la cirugía {asignado.FolioCirugia}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarEquipoAsync(Folio, cancelacion);
        Integrantes = resultado.Valor;
        Errores = resultado.Errores;
    }
}
