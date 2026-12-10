using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Reprogramar la cirugía (QX-04.1). La API valida la sala, el horario y el motivo.</summary>
public sealed class ReprogramacionForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Sala")]
    public string? ClaveSala { get; set; }

    [Display(Name = "Nuevo inicio")]
    public DateTime? InicioProgramado { get; set; }

    [Display(Name = "Motivo")]
    public string? Motivo { get; set; }
}

/// <summary>Suspender o cancelar la cirugía (QX-04.2 y QX-04.3). La API valida el motivo (QX-04.4).</summary>
public sealed class MotivoForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Motivo")]
    public string? Motivo { get; set; }
}
