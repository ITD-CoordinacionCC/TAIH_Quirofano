namespace Quirofano.Api.Domain.POCOS;

/// <summary>Lo que Quirófano usa de la persona que regresa Trabajo Social (ENV-004).</summary>
public sealed record PersonaPersonal(Guid PersonalUuid, string NombreCompleto, bool Activo);
