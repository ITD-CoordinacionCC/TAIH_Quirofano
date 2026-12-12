using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel de la ficha de una cirugía (QX-19): la consulta todo el personal por su folio.</summary>
public class FichaModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    private const string SinFolio = "Sin folio todavía";

    private static readonly Dictionary<SituacionPaso, string> Colores = new()
    {
        [SituacionPaso.Hecho] = "success",
        [SituacionPaso.Siguiente] = "primary",
        [SituacionPaso.Pendiente] = "secondary",
    };

    public GuiaCirugia? Guia => Ficha is null ? null : new GuiaCirugia(Ficha, User);

    public void OnGet()
    {
        // La ficha la carga PaginaCirugia antes de mostrar la página.
    }

    public static string Color(SituacionPaso situacion) => Colores[situacion];

    public static string Lista(List<string> folios) => folios.Count == 0 ? SinFolio : string.Join(", ", folios);

    public static string Lista(string? folio) => folio ?? SinFolio;
}
