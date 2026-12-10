namespace Quirofano.Web.Models;

/// <summary>Respuesta del acceso a una sala (QX-01.6 y QX-01.7).</summary>
public sealed record AccesoSalaModel(string ClaveSala, Guid PersonalUuid, bool Autorizado, string? FolioCirugia);
