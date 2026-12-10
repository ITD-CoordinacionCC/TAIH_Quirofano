using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de los estudios de imagen (QX-12): el cirujano busca la cirugía, pide una fluoroscopía
/// o una radiografía portátil a Imagenología y confirma con ella que la recibió (QX-12.2).
/// </summary>
public class ImagenPageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    /// <summary>Folio de Imagenología que se confirma; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Confirmar { get; set; }

    public EstudiosImagenCirugiaModel? Cirugia { get; private set; }

    public ConfirmacionEstudioImagenModel? Confirmacion { get; private set; }

    /// <summary>Se pide mientras la cirugía se prepara o está en curso (la API lo vuelve a validar).</summary>
    public bool PuedePedir => Cirugia is not null && Constantes.EstadosDuranteCirugia.Contains(Cirugia.EstadoCirugia);

    public List<string> Estudios => Constantes.EstudiosImagen;

    public SelectList Cirujanos =>
        new(Cirugia?.Cirujanos ?? [], nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto));

    public EstudioImagenForm Estudio { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        Estudio = new EstudioImagenForm { FolioCirugia = Folio ?? string.Empty };
        await CargarAsync(cancelacion);
        if (Cirugia is null || string.IsNullOrWhiteSpace(Confirmar))
        {
            return;
        }

        var confirmacion = await cirugias.ConfirmarEstudioImagenAsync(Cirugia.FolioCirugia, Confirmar, cancelacion);
        Confirmacion = confirmacion.Valor;
        Errores.AddRange(confirmacion.Errores);
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Estudio))] EstudioImagenForm estudio, CancellationToken cancelacion)
    {
        Folio = estudio.FolioCirugia;
        Estudio = estudio;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.PedirEstudioImagenAsync(estudio, cancelacion);
        if (resultado.Valor is { } pedido)
        {
            Mensaje = $"Se pidió {pedido.Estudio} para la cirugía {pedido.FolioCirugia}; Imagenología dio el folio {pedido.FolioImagenologia}.";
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

        var resultado = await cirugias.ConsultarEstudiosImagenAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
