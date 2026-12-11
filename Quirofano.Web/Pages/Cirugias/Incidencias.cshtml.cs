using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel de las incidencias (QX-14): el equipo quirúrgico registra lo que pasó en una cirugía.</summary>
public class IncidenciasPageModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    public IncidenciaForm Incidencia { get; private set; } = new();

    public List<string> Tipos => Constantes.TiposIncidencia;

    public List<string> Errores { get; private set; } = [];

    /// <summary>El formulario aparece cuando ya se eligió la cirugía, o al mostrar los errores de un envío.</summary>
    public bool MostrarFormulario => !string.IsNullOrWhiteSpace(Folio) || HttpMethods.IsPost(Request.Method);

    public void OnGet() => Incidencia.FolioCirugia = Folio;

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Incidencia))] IncidenciaForm incidencia, CancellationToken cancelacion)
    {
        Incidencia = incidencia;
        Folio = incidencia.FolioCirugia;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await Cirugias.RegistrarIncidenciaAsync(incidencia, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"Se registró la incidencia de la cirugía {registrada.FolioCirugia}; folio en Expediente {registrada.FolioDocumento}.";
            return RedirectToPage(new { folio = registrada.FolioCirugia });
        }

        Errores = resultado.Errores;
        return Page();
    }
}
