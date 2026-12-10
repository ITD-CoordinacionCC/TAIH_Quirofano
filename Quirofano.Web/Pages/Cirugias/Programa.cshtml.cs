using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel del programa quirúrgico del día (QX-19): todo el personal lo consulta por fecha, sala y estado.</summary>
public class ProgramaPageModel(CirugiasService cirugias, SalasService salas) : PageModel
{
    /// <summary>yyyy-MM-dd; sin fecha, la API da el programa de hoy.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Fecha { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ClaveSala { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Estado { get; set; }

    public ProgramaQuirurgicoModel? Programa { get; private set; }

    public List<SalaModel> Salas { get; private set; } = [];

    public SelectList OpcionesSala => new(Salas, nameof(SalaModel.ClaveSala), nameof(SalaModel.ClaveSala), ClaveSala);

    public SelectList OpcionesEstado => new(Constantes.EstadosCirugia, Estado);

    public List<string> Errores { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        var programa = await cirugias.ConsultarProgramaAsync(Fecha, ClaveSala, Estado, cancelacion);
        Programa = programa.Valor;
        Errores = programa.Errores;
        Fecha = Programa?.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? Fecha;
        Salas = (await salas.ConsultarAsync(cancelacion)).Valor ?? [];
    }

    public static string Hora(DateTime hora) => hora.ToString("HH:mm", CultureInfo.InvariantCulture);
}
