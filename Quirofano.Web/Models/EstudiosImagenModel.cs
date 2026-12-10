using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>La cirugía, sus cirujanos y los estudios de imagen que se le han pedido (QX-12).</summary>
public sealed record EstudiosImagenCirugiaModel(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoModel> Cirujanos, List<EstudioImagenModel> Estudios);

/// <summary>Estudio de imagen pedido, con el folio de Imagenología (QX-12.1).</summary>
public sealed record EstudioImagenModel(
    string FolioCirugia, string Estudio, string Indicaciones, Guid CirujanoUuid, string FolioImagenologia, string Responsable, DateTime SolicitadoEn);

/// <summary>Lo que Imagenología tiene del estudio (QX-12.2).</summary>
public sealed record ConfirmacionEstudioImagenModel(
    string FolioCirugia,
    string FolioImagenologia,
    string EstudioPedido,
    bool Recibida,
    string? EstudioRecibido,
    string? EstadoImagenologia,
    DateTime? FechaActualizacion,
    bool Coincide);

/// <summary>Formulario del estudio de imagen (QX-12.1). La API valida el estudio, las indicaciones y el cirujano.</summary>
public sealed class EstudioImagenForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Estudio")]
    public string? Estudio { get; set; }

    [Display(Name = "Indicaciones")]
    public string? Indicaciones { get; set; }

    [Display(Name = "Cirujano que lo pide")]
    public Guid? CirujanoUuid { get; set; }
}
