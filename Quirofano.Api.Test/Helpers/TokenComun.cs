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

    /// <summary>El nombre con que va el claim del módulo.</summary>
    public string NombreModulo { get; init; } = Claims.Modulo;

    /// <summary>El claim rol; varios separados por comas van como varios claims.</summary>
    public string Rol { get; init; } = Roles.Servicio;

    /// <summary>Nombre y valor de un claim de más; sin nombre, el token no lo lleva.</summary>
    public string? OtroNombre { get; init; }

    public string? OtroValor { get; init; }

    public string Emisor { get; init; } = "hospital-seguridad";

    public string Audiencia { get; init; } = "hospital-api";

    public string Llave { get; init; } = QuirofanoApiLlaveComunFactory.LlaveComun;

    public string Sujeto { get; init; } = "consulta-externa";

    /// <summary>Minutos desde la hora de las pruebas en que se emitió; vale una hora.</summary>
    public int EmitidoHaceMinutos { get; init; }

    public string Firmar()
    {
        var desde = Reloj.Inicio.AddMinutes(-EmitidoHaceMinutos).UtcDateTime;
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = Sujeto,
            [NombreModulo] = UnoOVarios(Modulo),
            [Claims.Rol] = UnoOVarios(Rol),
        };
        if (OtroNombre is not null)
        {
            claims[OtroNombre] = OtroValor!;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emisor,
            Audience = Audiencia,
            Claims = claims,
            IssuedAt = desde,
            NotBefore = desde,
            Expires = desde.AddHours(1),
            SigningCredentials = Credenciales(Llave),
        });
    }

    /// <summary>Firma con la llave común un contenido escrito a mano, por ejemplo con claves repetidas.</summary>
    public static string FirmarContenido(string json) =>
        new JsonWebTokenHandler().CreateToken(json, Credenciales(QuirofanoApiLlaveComunFactory.LlaveComun));

    private static SigningCredentials Credenciales(string llave) =>
        new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(llave)), SecurityAlgorithms.HmacSha256);

    private static object UnoOVarios(string valores) => valores.Split(',') is [var unico] ? unico : valores.Split(',');
}
