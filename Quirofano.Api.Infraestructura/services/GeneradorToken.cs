using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.services;

public sealed class GeneradorToken(IOptions<OpcionesJwt> opciones, TimeProvider reloj) : IGeneradorToken
{
    private const int SegundosPorMinuto = 60;

    private readonly JsonWebTokenHandler manejador = new();

    public TokenResponse Generar(Cuenta cuenta)
    {
        var jwt = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = cuenta.ClientId,
            [Claims.Rol] = cuenta.Rol,
        };
        if (cuenta.Modulo is not null)
        {
            claims[Claims.Modulo] = cuenta.Modulo;
        }

        var token = manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Emisor,
            Audience = jwt.Audiencia,
            Claims = claims,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = ahora.AddMinutes(jwt.VigenciaMinutos),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Llave)), SecurityAlgorithms.HmacSha256),
        });

        return new TokenResponse(token, TiposRespuesta.Bearer, jwt.VigenciaMinutos * SegundosPorMinuto);
    }
}
