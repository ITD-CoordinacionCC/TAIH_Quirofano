using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario del jefe para asignar al encargado de la verificación (QX-06.1). La API valida que sea del equipo y su rol.</summary>
public sealed class EncargadoForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige al encargado.")]
    [Display(Name = "Encargado")]
    public string PersonalUuid { get; set; } = string.Empty;
}
