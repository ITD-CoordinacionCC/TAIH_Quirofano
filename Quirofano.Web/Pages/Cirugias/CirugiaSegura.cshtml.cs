using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de la lista de cirugía segura (QX-07): la circulante busca la cirugía por folio,
/// registra sus fases en orden, el conteo de gasas e instrumental, y la termina.
/// </summary>
public class CirugiaSeguraModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public ListaCirugiaSeguraModel? Lista { get; private set; }

    /// <summary>La fase que toca registrar, con sus puntos; null si ya están las tres o no hay cirugía.</summary>
    public FaseModel? SiguienteFase => Lista?.Fases.Find(fase => fase.Fase == Lista.SiguienteFase);

    public ConteoForm Conteo { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostFaseAsync([Bind(Prefix = "Fase")] FaseForm fase, CancellationToken cancelacion)
    {
        Folio = fase.FolioCirugia;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.RegistrarFaseAsync(fase, cancelacion);
        return await ResponderAsync(
            resultado.Errores, $"Se registró la fase {fase.Fase} de la cirugía {fase.FolioCirugia}.", cancelacion);
    }

    public async Task<IActionResult> OnPostConteoAsync([Bind(Prefix = nameof(Conteo))] ConteoForm conteo, CancellationToken cancelacion)
    {
        Folio = conteo.FolioCirugia;
        Conteo = conteo;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.RegistrarConteoAsync(conteo, cancelacion);
        var mensaje = resultado.Valor is { CuentaCorrecta: true }
            ? $"Se registró el conteo de la cirugía {conteo.FolioCirugia}; la cuenta es correcta."
            : $"Se registró el conteo de la cirugía {conteo.FolioCirugia}; la cuenta no coincide.";
        return await ResponderAsync(resultado.Errores, mensaje, cancelacion);
    }

    public async Task<IActionResult> OnPostTerminarAsync(string folioCirugia, CancellationToken cancelacion)
    {
        Folio = folioCirugia;
        var resultado = await cirugias.TerminarAsync(folioCirugia, cancelacion);
        return await ResponderAsync(resultado.Errores, $"Se terminó la cirugía {folioCirugia}.", cancelacion);
    }

    public static string Hora(DateTime? hora) => hora?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Con éxito vuelve a la cirugía con un mensaje; con error, muestra los mensajes de la API.</summary>
    private async Task<IActionResult> ResponderAsync(List<string> errores, string mensaje, CancellationToken cancelacion)
    {
        if (errores.Count == 0)
        {
            Mensaje = mensaje;
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, errores);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarCirugiaSeguraAsync(Folio, cancelacion);
        Lista = resultado.Valor;
        Errores = resultado.Errores;
    }
}
