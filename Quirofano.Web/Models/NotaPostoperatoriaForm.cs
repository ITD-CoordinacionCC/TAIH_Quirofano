using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>
/// Formulario del cirujano (QX-09.1). Los datos de la nota no se exigen aquí: la API señala cada
/// uno que falta (QX-09.2) y la página conserva lo capturado para completarlo. Las piezas vacías
/// no se envían.
/// </summary>
public sealed class NotaPostoperatoriaForm
{
    public const int Piezas = 3;

    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Cirujano")]
    public Guid? CirujanoUuid { get; set; }

    [Display(Name = "Procedimiento realizado")]
    public string? ProcedimientoRealizado { get; set; }

    [Display(Name = "Hallazgos")]
    public string? Hallazgos { get; set; }

    [Display(Name = "Sangrado (ml)")]
    public int? SangradoMl { get; set; }

    [Display(Name = "Complicaciones")]
    public string? Complicaciones { get; set; }

    public List<string?> PiezasPatologia { get; set; } = [];
}
