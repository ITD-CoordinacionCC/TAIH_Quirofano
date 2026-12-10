using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario de registro de una sala (QX-01.1). La API vuelve a validar todo.</summary>
public sealed class RegistroSalaForm
{
    [Required(ErrorMessage = "La clave de la sala es obligatoria.")]
    [StringLength(10, ErrorMessage = "La clave de la sala admite hasta 10 caracteres.")]
    [Display(Name = "Clave")]
    public string ClaveSala { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre de la sala es obligatorio.")]
    [StringLength(80, ErrorMessage = "El nombre de la sala admite hasta 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo de sala es obligatorio.")]
    [Display(Name = "Tipo")]
    public string Tipo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El estado de la sala es obligatorio.")]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = string.Empty;
}
