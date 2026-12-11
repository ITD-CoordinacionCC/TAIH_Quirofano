using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Infraestructura.services;

/// <summary>
/// Firma el token de servicio que Quirófano presenta a otros módulos (equipo.md, "Token de
/// servicio"): HS256, sub quirofano, modulo QX y rol SERVICIO. Va con QX_LLAVE_SERVICIO y el emisor
/// de Quirófano, salvo para los módulos de ModulosDestinoLlaveComun, que lo reciben con la llave
/// común del hospital mientras QX_LLAVE_COMUN tenga valor.
/// </summary>
public sealed class GeneradorTokenServicio(
    IOptions<OpcionesTokenServicio> opciones, IOptions<OpcionesLlaveComun> llaveComun, TimeProvider reloj)
{
    public const string Sujeto = "quirofano";
    public const string Modulo = "QX";

    private readonly JsonWebTokenHandler manejador = new();

    /// <param name="moduloDestino">El módulo al que se llama, como en Modulos:&lt;Modulo&gt;.</param>
    public string Generar(string moduloDestino)
    {
        var servicio = opciones.Value;
        var comun = llaveComun.Value;
        var (emisor, audiencia, llave) = comun.FirmaHacia(moduloDestino)
            ? (comun.Emisor, comun.Audiencia, comun.Llave)
            : (servicio.Emisor, servicio.Audiencia, servicio.Llave);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emisor,
            Audience = audiencia,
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
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(llave)), SecurityAlgorithms.HmacSha256),
        });
    }
}
