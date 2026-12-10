using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Salas;

/// <summary>ViewModel del acceso a una sala (QX-01.6 y QX-01.7).</summary>
public class AccesoModel(SalasService salas) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? ClaveSala { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? PersonalUuid { get; set; }

    public AccesoSalaModel? Acceso { get; private set; }

    public List<string> Errores { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(ClaveSala) && string.IsNullOrWhiteSpace(PersonalUuid))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ClaveSala) || !Guid.TryParse(PersonalUuid, out var personal))
        {
            Errores = ["Escribe la clave de la sala y el identificador (UUID) de la persona."];
            return;
        }

        var resultado = await salas.ConsultarAccesoAsync(ClaveSala, personal, cancelacion);
        Acceso = resultado.Valor;
        Errores = resultado.Errores;
    }
}
