using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de la nota postoperatoria (QX-09): el cirujano busca la cirugía terminada y registra
/// la nota, que se envía a Expediente. Si le faltan datos, la página los señala y conserva lo
/// capturado para completarlos (QX-09.2).
/// </summary>
public class NotaPostoperatoriaPageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public NotaCirugiaModel? Cirugia { get; private set; }

    /// <summary>Se registra una vez, con la cirugía terminada (QX-09.3).</summary>
    public bool PuedeRegistrar => Cirugia is { Nota: null, EstadoCirugia: Constantes.EstadoTerminada };

    public SelectList Cirujanos =>
        new(Cirugia?.Cirujanos ?? [], nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto));

    public NotaPostoperatoriaForm Nota { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        await CargarAsync(cancelacion);
        Nota = new NotaPostoperatoriaForm { FolioCirugia = Folio ?? string.Empty, ProcedimientoRealizado = Cirugia?.ProcedimientoProgramado };
        Completar(Nota);
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Nota))] NotaPostoperatoriaForm nota, CancellationToken cancelacion)
    {
        Folio = nota.FolioCirugia;
        Nota = nota;
        Completar(Nota);
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.RegistrarNotaAsync(nota, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"Se registró la nota postoperatoria de la cirugía {registrada.FolioCirugia}; quedó en Expediente con el folio {registrada.FolioDocumento}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Cuenta(bool? correcta) => correcta switch
    {
        true => "correcta",
        false => "no cuadra",
        null => "sin conteo",
    };

    /// <summary>Deja siempre los renglones de piezas para capturar.</summary>
    private static void Completar(NotaPostoperatoriaForm nota)
    {
        while (nota.PiezasPatologia.Count < NotaPostoperatoriaForm.Piezas)
        {
            nota.PiezasPatologia.Add(null);
        }
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarNotaAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
