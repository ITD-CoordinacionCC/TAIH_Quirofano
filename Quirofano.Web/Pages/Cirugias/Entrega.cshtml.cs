using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de la entrega a recuperación (QX-13): la circulante busca la cirugía terminada y
/// entrega al paciente a Piso con el tipo de anestesia y las indicaciones postoperatorias.
/// </summary>
public class EntregaPageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public EntregaCirugiaModel? Cirugia { get; private set; }

    /// <summary>Se entrega una cirugía terminada que todavía no se entrega.</summary>
    public bool PuedeEntregar => Cirugia is { EstadoCirugia: Constantes.EstadoTerminada, Entrega: null };

    /// <summary>Las circulantes del equipo, por nombre.</summary>
    public SelectList Circulantes =>
        new(Cirugia?.Circulantes ?? [], nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto));

    public List<string> TiposAnestesia => Constantes.TiposAnestesia;

    public EntregaForm Entrega { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Entrega))] EntregaForm entrega, CancellationToken cancelacion)
    {
        Folio = entrega.FolioCirugia;
        Entrega = entrega;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.EntregarAsync(entrega, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"El paciente de la cirugía {registrada.FolioCirugia} se entregó a Piso con el ingreso {registrada.FolioIngreso}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Hora(DateTime hora) => hora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarEntregaAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
