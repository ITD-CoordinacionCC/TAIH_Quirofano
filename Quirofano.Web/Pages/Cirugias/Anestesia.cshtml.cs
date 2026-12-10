using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel del registro anestésico (QX-08): el anestesiólogo busca la cirugía y registra la
/// anestesia, que se envía a Expediente como nota anestésica.
/// </summary>
public class AnestesiaPageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public AnestesiaCirugiaModel? Cirugia { get; private set; }

    /// <summary>Se registra una vez, desde la preparación hasta que termina (QX-08.3).</summary>
    public bool PuedeRegistrar => Cirugia is { Anestesia: null } && Constantes.EstadosAnestesia.Contains(Cirugia.EstadoCirugia);

    public SelectList Anestesiologos =>
        new(Cirugia?.Anestesiologos ?? [], nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto));

    public List<string> TiposAnestesia => Constantes.TiposAnestesia;

    public List<int> ClasificacionesAsa => Constantes.ClasificacionesAsa;

    public AnestesiaForm Anestesia { get; private set; } = NuevoFormulario();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Anestesia))] AnestesiaForm anestesia, CancellationToken cancelacion)
    {
        Folio = anestesia.FolioCirugia;
        Anestesia = anestesia;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.RegistrarAnestesiaAsync(anestesia, cancelacion);
        if (resultado.Valor is { } registro)
        {
            Mensaje = $"Se registró la anestesia de la cirugía {registro.FolioCirugia}; la nota anestésica quedó en Expediente con el folio {registro.FolioDocumento}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Hora(DateTime? hora) => hora?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "sin registrar";

    private static AnestesiaForm NuevoFormulario() => new()
    {
        Medicamentos = Enumerable.Range(0, AnestesiaForm.Renglones).Select(_ => new MedicamentoForm()).ToList(),
        Eventos = Enumerable.Range(0, AnestesiaForm.Renglones).Select(_ => new EventoForm()).ToList(),
    };

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarAnestesiaAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
