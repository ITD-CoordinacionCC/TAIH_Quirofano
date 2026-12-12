using System.Security.Claims;
using Quirofano.Api.Domain.Constantes;

namespace Quirofano.Api;

/// <summary>
/// Lo que se lee del token. rol y modulo pueden venir repetidos, así que se busca el que
/// corresponde y no el primero.
/// </summary>
public static class UsuarioActual
{
    /// <summary>El módulo del token que está entre los aceptados; null si ninguno.</summary>
    public static string? ModuloEntre(this ClaimsPrincipal usuario, IReadOnlyCollection<string> aceptados) =>
        usuario.FindAll(Claims.Modulo).Select(claim => claim.Value).FirstOrDefault(aceptados.Contains);

    /// <summary>
    /// Quien registra, como lo conocen los demás módulos. Las políticas de personas ya
    /// garantizan que venga.
    /// </summary>
    public static string PersonalUuid(this ClaimsPrincipal usuario) => usuario.FindFirst(Claims.PersonalUuid)!.Value;

    public static bool TienePersonalUuid(this ClaimsPrincipal usuario) =>
        Guid.TryParse(usuario.FindFirst(Claims.PersonalUuid)?.Value, out _);

    /// <summary>Todos sus roles de Quirófano; en una cuenta de servicio, SERVICIO.</summary>
    public static List<string> RolesDeQuirofano(this ClaimsPrincipal usuario)
    {
        var roles = usuario.FindAll(Claims.Rol).Select(claim => claim.Value).ToList();
        var propios = roles.Where(Roles.Personal.Contains).Distinct().ToList();
        return propios.Count == 0 && roles.Contains(Roles.Servicio) ? [Roles.Servicio] : propios;
    }
}
