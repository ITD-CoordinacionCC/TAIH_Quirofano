using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario de una fase de cirugía segura (QX-07.1). La API revisa que estén todos los puntos y el orden.</summary>
public sealed class FaseForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "Falta la fase que se registra.")]
    public string Fase { get; set; } = string.Empty;

    public List<string> Puntos { get; set; } = [];
}
