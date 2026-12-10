using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario para programar una solicitud (QX-03.1). La API vuelve a validar todo.</summary>
public sealed class ProgramacionForm
{
    [Required(ErrorMessage = "Falta la solicitud que se programa.")]
    public string FolioSolicitud { get; set; } = string.Empty;

    [Required(ErrorMessage = "La sala es obligatoria.")]
    [Display(Name = "Sala")]
    public string ClaveSala { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha y hora de inicio son obligatorias.")]
    [Display(Name = "Inicio")]
    public DateTime? InicioProgramado { get; set; }
}
