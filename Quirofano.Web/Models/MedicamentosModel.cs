using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>Lo que la página muestra del pedido que recibió Farmacia: el folio del despacho y su estado (QX-22.1).</summary>
public sealed record DespachoFarmaciaModel(string FolioCirugia, string FolioDespacho, string EstadoFarmacia, bool AlergiasValidadasExpediente);

public sealed record MedicamentoPedidoModel(string? ClaveMedicamento, string? Dosis, string? ViaAdministracion, int? Cantidad);

/// <summary>Formulario del pedido de medicamentos (QX-22.1); la API valida los medicamentos.</summary>
public sealed class PedidoMedicamentosForm
{
    [Required(ErrorMessage = "Falta el folio de la cirugía.")]
    [Display(Name = "Folio de la cirugía")]
    public string? FolioCirugia { get; set; }

    [Required(ErrorMessage = "Falta el UUID del anestesiólogo.")]
    [Display(Name = "UUID del anestesiólogo")]
    public Guid? AnestesiologoUuid { get; set; }

    public List<MedicamentoPedidoForm> Medicamentos { get; set; } = [];
}

public sealed class MedicamentoPedidoForm
{
    public string? ClaveMedicamento { get; set; }

    public string? Dosis { get; set; }

    public string? ViaAdministracion { get; set; }

    public int? Cantidad { get; set; }

    public bool Vacio => string.IsNullOrWhiteSpace(ClaveMedicamento) && string.IsNullOrWhiteSpace(Dosis)
        && string.IsNullOrWhiteSpace(ViaAdministracion) && Cantidad is null;
}
