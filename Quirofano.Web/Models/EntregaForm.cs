using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario de la circulante para entregar al paciente a Piso (QX-13.1). La API vuelve a validar todo.</summary>
public sealed class EntregaForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo de anestesia es obligatorio.")]
    [Display(Name = "Tipo de anestesia")]
    public string TipoAnestesia { get; set; } = string.Empty;

    [Required(ErrorMessage = "Las indicaciones postoperatorias son obligatorias.")]
    [StringLength(500, ErrorMessage = "Las indicaciones no pueden pasar de 500 caracteres.")]
    [Display(Name = "Indicaciones postoperatorias")]
    public string IndicacionesPostoperatorias { get; set; } = string.Empty;

    [Required(ErrorMessage = "Falta la circulante que entrega al paciente.")]
    [Display(Name = "Circulante que entrega")]
    public Guid? EntregadoPorUuid { get; set; }
}
