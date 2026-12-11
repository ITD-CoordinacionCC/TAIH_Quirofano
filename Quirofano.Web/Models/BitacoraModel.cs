using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>El reporte de la bitácora de un día (QX-15.6).</summary>
public sealed record BitacoraModel(DateOnly Fecha, string? ClaveSala, string? Equipo, string? Tipo, List<AccionBitacoraModel> Acciones);

public sealed record AccionBitacoraModel(
    Guid Clave,
    string Tipo,
    string? ClaveSala,
    string? ClaveArticulo,
    string? NumeroInventario,
    string? Observaciones,
    string? EstadoResultante,
    string Responsable,
    DateTime RegistradaEn);

/// <summary>Formulario de una acción de la bitácora (QX-15.1); la API valida qué datos pide cada tipo.</summary>
public sealed class AccionBitacoraForm
{
    [Required(ErrorMessage = "Elige el tipo de acción.")]
    [Display(Name = "Tipo")]
    public string? Tipo { get; set; }

    [Display(Name = "Sala")]
    public string? ClaveSala { get; set; }

    [Display(Name = "Clave del artículo")]
    public string? ClaveArticulo { get; set; }

    [Display(Name = "Número de inventario")]
    public string? NumeroInventario { get; set; }

    [Display(Name = "Observaciones")]
    public string? Observaciones { get; set; }
}
