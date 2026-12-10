using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario del encargado: cada punto con Sí o No (QX-06.9). La API revisa que estén todos.</summary>
public sealed class VerificacionForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    /// <summary>Por punto: true (Sí), false (No); un punto sin contestar no llega.</summary>
    public Dictionary<string, bool?> Respuestas { get; set; } = [];
}
