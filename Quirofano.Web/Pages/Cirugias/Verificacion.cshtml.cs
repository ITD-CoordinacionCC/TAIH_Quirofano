using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de la verificación preoperatoria (QX-06): el jefe asigna al encargado y el encargado
/// revisa lo que responden los otros módulos, contesta cada punto con Sí o No y la registra.
/// </summary>
public class VerificacionModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    public VerificacionCirugiaModel? Verificacion { get; private set; }

    /// <summary>Solo se verifica una cirugía programada (QX-06.8).</summary>
    public bool Programada => Verificacion?.EstadoCirugia == Constantes.EstadoProgramada;

    public EncargadoForm Encargado { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    /// <summary>Una cirugía que no quedó apta no sigue al quirófano: el siguiente paso es el programa.</summary>
    [TempData]
    public bool NoApta { get; set; }

    protected override string? FolioSiguiente => NoApta ? null : Folio;

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostEncargadoAsync([Bind(Prefix = nameof(Encargado))] EncargadoForm encargado, CancellationToken cancelacion)
    {
        Folio = encargado.FolioCirugia;
        Encargado = encargado;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await Cirugias.AsignarEncargadoAsync(encargado, cancelacion);
        return await ResponderAsync(
            resultado.Errores, $"Se asignó a {resultado.Valor?.Encargado} como encargado de la verificación de {encargado.FolioCirugia}.", cancelacion);
    }

    public async Task<IActionResult> OnPostVerificarAsync([Bind(Prefix = nameof(Verificacion))] VerificacionForm verificacion, CancellationToken cancelacion)
    {
        Folio = verificacion.FolioCirugia;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await Cirugias.RegistrarVerificacionAsync(verificacion, cancelacion);
        var registrada = resultado.Valor?.Verificacion;
        NoApta = registrada?.Resultado == Constantes.ResultadoNoApta;
        return await ResponderAsync(
            resultado.Errores,
            $"Verificación de {verificacion.FolioCirugia}: {registrada?.Resultado}. La cirugía quedó {registrada?.EstadoCirugia}.",
            cancelacion);
    }

    public static string Hora(DateTime hora) => hora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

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

        var resultado = await Cirugias.ConsultarVerificacionAsync(Folio, cancelacion);
        Verificacion = resultado.Valor;
        Errores = resultado.Errores;
    }
}
