namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Consumo registrado (QX-10.1).</summary>
public sealed record ConsumoResponse(
    string FolioCirugia,
    string Tipo,
    string? ClaveArticulo,
    string? Descripcion,
    int Cantidad,
    string? FolioEntrega,
    Guid? UnidadUid,
    Guid CirculanteUuid,
    string Responsable,
    DateTime RegistradoEn);

/// <summary>La cirugía, sus circulantes (quien registra) y sus consumos (QX-10).</summary>
public sealed record ConsumosCirugiaResponse(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoResponse> Circulantes, List<ConsumoResponse> Consumos);
