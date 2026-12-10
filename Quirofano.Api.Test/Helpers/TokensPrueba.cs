using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.config;

namespace Quirofano.Api.Test.Helpers;

public enum TokenPrueba
{
    Ninguno,
    Vencido,
    TodaviaNoVigente,
    FirmadoConOtraLlave,
}

/// <summary>Fabrica tokens que la API debe rechazar, sin mover el reloj compartido.</summary>
public static class TokensPrueba
{
    private const string OtraLlave = "otra-llave-que-no-es-la-de-la-api-0123456789abcdef";
    private static readonly JsonWebTokenHandler Manejador = new();

    public static string? Crear(TokenPrueba tipo) => tipo switch
    {
        TokenPrueba.Vencido => Firmar(Reloj.Inicio.AddHours(-2), QuirofanoApiFactory.LlavePrueba),
        TokenPrueba.TodaviaNoVigente => Firmar(Reloj.Inicio.AddHours(1), QuirofanoApiFactory.LlavePrueba),
        TokenPrueba.FirmadoConOtraLlave => Firmar(Reloj.Inicio, OtraLlave),
        _ => null,
    };

    private static string Firmar(DateTimeOffset desde, string llave) =>
        Manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "hospital-quirofano",
            Audience = "quirofano-api",
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = "prueba-token-cirujano",
                [Claims.Rol] = Roles.Cirujano,
            },
            IssuedAt = desde.UtcDateTime,
            NotBefore = desde.UtcDateTime,
            Expires = desde.AddMinutes(60).UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(llave)), SecurityAlgorithms.HmacSha256),
        });
}
