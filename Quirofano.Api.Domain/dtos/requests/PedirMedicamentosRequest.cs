namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folio}/medicamentos (QX-22.1): el anestesiólogo y los medicamentos.</summary>
public sealed record PedirMedicamentosRequest(Guid? AnestesiologoUuid, List<MedicamentoPedidoRequest>? Medicamentos);

public sealed record MedicamentoPedidoRequest(string? ClaveMedicamento, string? Dosis, string? ViaAdministracion, int? Cantidad);
