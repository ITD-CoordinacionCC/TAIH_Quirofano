namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>El pedido que recibió Farmacia, con el folio de su despacho (QX-22.1).</summary>
public sealed record DespachoFarmaciaResponse(
    Guid Clave,
    string FolioCirugia,
    string FolioReferencia,
    string FolioDespacho,
    string EstadoFarmacia,
    bool AlergiasValidadasExpediente,
    DateTime SolicitadoEn,
    List<MedicamentoDespachoResponse> Medicamentos);

public sealed record MedicamentoDespachoResponse(string ClaveMedicamento, string Dosis, string ViaAdministracion, int Cantidad);
