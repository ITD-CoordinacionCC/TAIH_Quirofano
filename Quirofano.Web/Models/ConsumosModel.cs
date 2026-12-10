using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>La cirugía, sus circulantes y sus consumos (QX-10).</summary>
public sealed record ConsumosCirugiaModel(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoModel> Circulantes, List<ConsumoModel> Consumos);

/// <summary>Consumo registrado; folioAlmacen es el folio que dio Almacén al material (QX-10.1).</summary>
public sealed record ConsumoModel(
    string FolioCirugia,
    string Tipo,
    string? ClaveArticulo,
    string? Descripcion,
    int Cantidad,
    string? FolioEntrega,
    Guid? UnidadUid,
    string? FolioAlmacen,
    Guid CirculanteUuid,
    string Responsable,
    DateTime RegistradoEn);

/// <summary>Formulario del consumo (QX-10.1). La API valida los datos de cada tipo.</summary>
public sealed class ConsumoForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Tipo")]
    public string? Tipo { get; set; }

    [Display(Name = "Clave del artículo")]
    public string? ClaveArticulo { get; set; }

    [Display(Name = "Medicamento")]
    public string? Descripcion { get; set; }

    [Display(Name = "Cantidad")]
    public int? Cantidad { get; set; }

    [Display(Name = "Folio de entrega")]
    public string? FolioEntrega { get; set; }

    [Display(Name = "UID de la unidad")]
    public Guid? UnidadUid { get; set; }

    [Display(Name = "Circulante")]
    public Guid? CirculanteUuid { get; set; }
}
