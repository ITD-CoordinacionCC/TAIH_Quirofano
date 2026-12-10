using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario del jefe para asignar al encargado de la verificación (QX-06.1). La API valida la cuenta y su rol.</summary>
public sealed class EncargadoForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "El usuario del encargado es obligatorio.")]
    [StringLength(60, ErrorMessage = "El usuario no puede pasar de 60 caracteres.")]
    [Display(Name = "Usuario del encargado (enfermería o anestesiología)")]
    public string Usuario { get; set; } = string.Empty;
}
