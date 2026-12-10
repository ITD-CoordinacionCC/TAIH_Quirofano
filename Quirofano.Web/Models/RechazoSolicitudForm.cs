using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario para rechazar una solicitud con su motivo (QX-02.5). La API vuelve a validar todo.</summary>
public sealed class RechazoSolicitudForm
{
    [Required(ErrorMessage = "Falta la solicitud que se rechaza.")]
    public string FolioSolicitud { get; set; } = string.Empty;

    [Required(ErrorMessage = "El motivo del rechazo es obligatorio.")]
    [StringLength(500, ErrorMessage = "El motivo del rechazo admite hasta 500 caracteres.")]
    [Display(Name = "Motivo del rechazo")]
    public string Motivo { get; set; } = string.Empty;
}
