using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Formulario del pedido urgente de sangre (QX-11.1). La API valida el componente y las unidades (QX-11.2).</summary>
public sealed class PedidoSangreForm
{
    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Display(Name = "Componente")]
    public string? Componente { get; set; }

    [Display(Name = "Unidades")]
    public int? Unidades { get; set; }
}
