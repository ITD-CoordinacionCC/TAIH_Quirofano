using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario para asignar a una persona al equipo (QX-05.1). La API vuelve a validar todo.</summary>
public sealed class IntegranteForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "La persona es obligatoria.")]
    [Display(Name = "Persona (UUID de Trabajo Social)")]
    public Guid? PersonalUuid { get; set; }

    [Required(ErrorMessage = "El rol es obligatorio.")]
    [Display(Name = "Rol")]
    public string Rol { get; set; } = string.Empty;
}
