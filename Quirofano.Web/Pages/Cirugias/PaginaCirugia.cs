using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// Base de las páginas que trabajan sobre una cirugía: su folio, la lista de las cirugías de hoy
/// para elegirla, su ficha para mostrar el estado y, después de una acción, el aviso con lo que sigue.
/// </summary>
public abstract class PaginaCirugia(CirugiasService cirugias) : PageModel
{
    protected CirugiasService Cirugias { get; } = cirugias;

    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    /// <summary>El programa de hoy; vacío si no hay cirugías o la API no respondió.</summary>
    public List<CirugiaProgramaModel> CirugiasDelDia { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    /// <summary>La cirugía del folio; null sin folio o si la API no la dio.</summary>
    public FichaCirugiaModel? Ficha { get; private set; }

    public List<string> ErroresFicha { get; private set; } = [];

    public AvisoExito? Aviso => Mensaje is null
        ? null
        : new AvisoExito(Mensaje, Folio, Ficha is null ? null : new GuiaCirugia(Ficha, User));

    /// <summary>El programa y la ficha se consultan solo cuando la página se va a mostrar, no antes de redirigir.</summary>
    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var ejecutado = await next();
        if (ejecutado.Result is PageResult)
        {
            var programa = await Cirugias.ConsultarProgramaAsync(null, null, null, HttpContext.RequestAborted);
            CirugiasDelDia = programa.Valor?.Cirugias ?? [];
            await CargarFichaAsync();
        }
    }

    private async Task CargarFichaAsync()
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await Cirugias.ConsultarFichaAsync(Folio, HttpContext.RequestAborted);
        Ficha = resultado.Valor;
        ErroresFicha = resultado.Errores;
    }
}
