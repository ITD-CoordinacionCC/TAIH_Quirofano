using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Infraestructura.services;

/// <summary>
/// Firma el token de servicio que Quirófano presenta a otros módulos (equipo.md, "Token de
/// servicio"): HS256 con QX_LLAVE_SERVICIO, sub quirofano, modulo QX y rol SERVICIO.
/// </summary>
public sealed class GeneradorTokenServicio(IOptions<OpcionesTokenServicio> opciones, TimeProvider reloj)
{
    public const string Sujeto = "quirofano";
    public const string Modulo = "QX";

    private readonly JsonWebTokenHandler manejador = new();

    public string Generar()
    {
        var servicio = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = servicio.Emisor,
            Audience = servicio.Audiencia,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = Sujeto,
                [Claims.Modulo] = Modulo,
                [Claims.Rol] = Roles.Servicio,
            },
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = ahora.AddMinutes(servicio.VigenciaMinutos),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(servicio.Llave)), SecurityAlgorithms.HmacSha256),
        });
    }
}
