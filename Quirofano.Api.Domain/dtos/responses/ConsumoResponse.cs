namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Consumo registrado; folioAlmacen es el folio que dio Almacén al material (QX-10.1).</summary>
public sealed record ConsumoResponse(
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

/// <summary>La cirugía, sus circulantes (quien registra) y sus consumos (QX-10).</summary>
public sealed record ConsumosCirugiaResponse(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoResponse> Circulantes, List<ConsumoResponse> Consumos);
