using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.Helpers;

/// <summary>Lo que lleva un token como los que Consulta Externa firma con la llave común.</summary>
public sealed record TokenComun
{
    /// <summary>El claim modulo; varios separados por comas van como varios claims.</summary>
    public string Modulo { get; init; } = "CE";

    public string Rol { get; init; } = Roles.Servicio;

    public string Emisor { get; init; } = "hospital-seguridad";

    public string Audiencia { get; init; } = "hospital-api";

    public string Llave { get; init; } = QuirofanoApiLlaveComunFactory.LlaveComun;

    public string Sujeto { get; init; } = "consulta-externa";

    /// <summary>Minutos desde la hora de las pruebas en que se emitió; vale una hora.</summary>
    public int EmitidoHaceMinutos { get; init; }

    public string Firmar()
    {
        var desde = Reloj.Inicio.AddMinutes(-EmitidoHaceMinutos).UtcDateTime;
        var modulos = Modulo.Split(',');
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emisor,
            Audience = Audiencia,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = Sujeto,
                [Claims.Modulo] = modulos is [var unico] ? unico : modulos,
                [Claims.Rol] = Rol,
            },
            IssuedAt = desde,
            NotBefore = desde,
            Expires = desde.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Llave)), SecurityAlgorithms.HmacSha256),
        });
    }
}
