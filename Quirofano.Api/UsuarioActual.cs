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

    /// <summary>El rol de Quirófano o el de servicio; si no trae ninguno, el primero que traiga.</summary>
    public static string? RolPropio(this ClaimsPrincipal usuario)
    {
        var roles = usuario.FindAll(Claims.Rol).Select(claim => claim.Value).ToList();
        return roles.Find(rol => rol == Roles.Servicio || Roles.Personal.Contains(rol)) ?? roles.FirstOrDefault();
    }
}
