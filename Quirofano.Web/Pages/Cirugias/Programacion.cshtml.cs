using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel para reprogramar, suspender o cancelar una cirugía (QX-04): el jefe de quirófano
/// busca la cirugía y elige el cambio con un motivo del catálogo.
/// </summary>
public class ProgramacionPageModel(CirugiasService servicio, SalasService salas) : PaginaCirugia(servicio)
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";

    public ProgramacionCirugiaModel? Cirugia { get; private set; }

    public List<SalaModel> Salas { get; private set; } = [];

    public List<string> Motivos => Constantes.MotivosMovimiento;

    public bool PuedeReprogramar => Permite(Constantes.EstadosReprogramar);

    public bool PuedeSuspender => Permite(Constantes.EstadosSuspender);

    public bool PuedeCancelar => Permite(Constantes.EstadosCancelar);

    public List<string> Errores { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostReprogramarAsync(
        [Bind(Prefix = "Reprogramacion")] ReprogramacionForm reprogramacion, CancellationToken cancelacion)
    {
        Folio = reprogramacion.FolioCirugia;
        return ModelState.IsValid
            ? await ResponderAsync(await Cirugias.ReprogramarAsync(reprogramacion, cancelacion), "se reprogramó", cancelacion)
            : await RecargarAsync(cancelacion);
    }

    public async Task<IActionResult> OnPostSuspenderAsync([Bind(Prefix = "Suspension")] MotivoForm motivo, CancellationToken cancelacion)
    {
        Folio = motivo.FolioCirugia;
        return ModelState.IsValid
            ? await ResponderAsync(await Cirugias.DetenerAsync(motivo, "suspension", cancelacion), "se suspendió", cancelacion)
            : await RecargarAsync(cancelacion);
    }

    public async Task<IActionResult> OnPostCancelarAsync([Bind(Prefix = "Cancelacion")] MotivoForm motivo, CancellationToken cancelacion)
    {
        Folio = motivo.FolioCirugia;
        return ModelState.IsValid
            ? await ResponderAsync(await Cirugias.DetenerAsync(motivo, "cancelacion", cancelacion), "se canceló", cancelacion)
            : await RecargarAsync(cancelacion);
    }

    public static string Hora(DateTime hora) => hora.ToString(FormatoHora, CultureInfo.InvariantCulture);

    private bool Permite(List<string> estados) => Cirugia is not null && estados.Contains(Cirugia.Estado);

    private async Task<IActionResult> ResponderAsync(ResultadoApi<ProgramacionCirugiaModel> resultado, string accion, CancellationToken cancelacion)
    {
        if (resultado.Valor is { } cirugia)
        {
            Mensaje = $"La cirugía {cirugia.FolioCirugia} {accion}: queda {cirugia.Estado} en {cirugia.ClaveSala}, de {Hora(cirugia.InicioProgramado)} a {Hora(cirugia.FinProgramado)}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    private async Task<IActionResult> RecargarAsync(CancellationToken cancelacion)
    {
        await CargarAsync(cancelacion);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await Cirugias.ConsultarProgramacionAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
        if (PuedeReprogramar)
        {
            Salas = (await salas.ConsultarAsync(cancelacion)).Valor ?? [];
        }
    }
}
