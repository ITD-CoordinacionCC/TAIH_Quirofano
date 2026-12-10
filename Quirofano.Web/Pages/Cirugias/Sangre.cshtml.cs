using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel del pedido urgente de sangre (QX-11): el anestesiólogo busca la cirugía, ve sus
/// pedidos y pide más sangre a Banco de Sangre, además de la reserva.
/// </summary>
public class SangrePageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public SangreCirugiaModel? Cirugia { get; private set; }

    /// <summary>Se pide sobre la reserva, mientras la cirugía se prepara o está en curso.</summary>
    public bool PuedePedir => Cirugia is { TieneReserva: true } && Constantes.EstadosDuranteCirugia.Contains(Cirugia.EstadoCirugia);

    public List<string> Componentes => Constantes.ComponentesSangre;

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = "Pedido")] PedidoSangreForm pedido, CancellationToken cancelacion)
    {
        Folio = pedido.FolioCirugia;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.PedirSangreAsync(pedido, cancelacion);
        if (resultado.Valor is { } registrado)
        {
            Mensaje = $"Se pidieron {registrado.Unidades} unidades de {registrado.Componente} para la cirugía {registrado.FolioCirugia}; folio de Banco de Sangre {registrado.FolioBancoSangre}.";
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

        var resultado = await cirugias.ConsultarSangreAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
