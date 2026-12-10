using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario del conteo de gasas e instrumental (QX-07.5). La API vuelve a validar todo.</summary>
public sealed class ConteoForm
{
    private const string FueraDeRango = "{0} debe estar entre 0 y 1000.";
    private const string Obligatorio = "{0} es obligatorio.";

    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = Obligatorio)]
    [Range(0, 1000, ErrorMessage = FueraDeRango)]
    [Display(Name = "Gasas entregadas")]
    public int? GasasEntregadas { get; set; }

    [Required(ErrorMessage = Obligatorio)]
    [Range(0, 1000, ErrorMessage = FueraDeRango)]
    [Display(Name = "Gasas contadas")]
    public int? GasasContadas { get; set; }

    [Required(ErrorMessage = Obligatorio)]
    [Range(0, 1000, ErrorMessage = FueraDeRango)]
    [Display(Name = "Instrumental entregado")]
    public int? InstrumentalEntregado { get; set; }

    [Required(ErrorMessage = Obligatorio)]
    [Range(0, 1000, ErrorMessage = FueraDeRango)]
    [Display(Name = "Instrumental contado")]
    public int? InstrumentalContado { get; set; }

    [Required(ErrorMessage = Obligatorio)]
    [Range(0, 1000, ErrorMessage = FueraDeRango)]
    [Display(Name = "Instrumental no utilizado")]
    public int? InstrumentalNoUtilizado { get; set; }
}
