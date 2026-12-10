namespace Quirofano.Web.Models;

/// <summary>Integrante del equipo quirúrgico (QX-05).</summary>
public sealed record IntegranteEquipoModel(string FolioCirugia, Guid PersonalUuid, string Rol, string NombreCompleto);
