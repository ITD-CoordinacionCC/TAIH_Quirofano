using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Lo que la página muestra de la incidencia registrada: su cirugía y el folio en Expediente (QX-14.1).</summary>
public sealed record IncidenciaModel(string FolioCirugia, string FolioDocumento);

/// <summary>Formulario de una incidencia (QX-14.1); la API valida el tipo, la descripción y la fecha.</summary>
public sealed class IncidenciaForm
{
    [Required(ErrorMessage = "Falta el folio de la cirugía.")]
    [Display(Name = "Folio de la cirugía")]
    public string? FolioCirugia { get; set; }

    [Required(ErrorMessage = "Falta el UUID de quien reporta.")]
    [Display(Name = "UUID de quien reporta")]
    public Guid? AutorUuid { get; set; }

    [Display(Name = "Tipo")]
    public string? Tipo { get; set; }

    [Display(Name = "Cuándo ocurrió")]
    public DateTime? FechaHora { get; set; }

    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }
}
