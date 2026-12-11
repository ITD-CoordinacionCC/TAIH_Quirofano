using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// Base de las páginas que trabajan sobre una cirugía: su folio, la lista de las cirugías de hoy
/// para elegirla y, después de una acción, el aviso con el siguiente paso del recorrido.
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

    /// <summary>El folio con que se abre el siguiente paso; null si la cirugía no sigue su recorrido.</summary>
    protected virtual string? FolioSiguiente => Folio;

    public AvisoExito? Aviso => Mensaje is null
        ? null
        : Navegacion.Aviso(Mensaje, PageContext.ActionDescriptor.ViewEnginePath, FolioSiguiente, User);

    /// <summary>El programa se consulta solo cuando la página se va a mostrar, no antes de redirigir.</summary>
    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var ejecutado = await next();
        if (ejecutado.Result is PageResult)
        {
            var programa = await Cirugias.ConsultarProgramaAsync(null, null, null, HttpContext.RequestAborted);
            CirugiasDelDia = programa.Valor?.Cirugias ?? [];
        }
    }
}
