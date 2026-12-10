namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Integrante del equipo quirúrgico (QX-05).</summary>
public sealed record IntegranteEquipoResponse(string FolioCirugia, Guid PersonalUuid, string Rol, string NombreCompleto);
