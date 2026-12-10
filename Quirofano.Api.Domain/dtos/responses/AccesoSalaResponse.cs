namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>folioCirugia va en null cuando el acceso se niega.</summary>
public sealed record AccesoSalaResponse(string ClaveSala, Guid PersonalUuid, bool Autorizado, string? FolioCirugia);
