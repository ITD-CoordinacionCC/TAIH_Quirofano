using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Quirofano.Api.Test.Helpers;

/// <summary>
/// Tokens como los de Seguridad Informática, firmados con una llave RSA que solo existe mientras
/// corren las pruebas. La API de pruebas la usa en lugar de descargar la de Seguridad: ninguna
/// prueba la llama. Quirofano.Web.Test enlaza este mismo archivo.
/// </summary>
public sealed record TokenSeguridad
{
    private const string ClienteDeSeguridad = "Seguridad";
    private const string LlaveHs256 = "llave-hs256-que-la-api-no-debe-aceptar-0123456789";
    private static readonly RsaSecurityKey Llave = new(RSA.Create(2048)) { KeyId = "prueba" };

    /// <summary>La hora de las pruebas; es la misma que Reloj.Inicio.</summary>
    private static readonly DateTime Ahora = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    public string Sujeto { get; init; } = "3f0c6b1e-2a4d-4c55-9a7e-0b1c2d3e4f50";

    /// <summary>Sin él, como en las cuentas de servicio.</summary>
    public string? PersonalUuid { get; init; }

    /// <summary>Varios separados por comas van como varios claims.</summary>
    public string Rol { get; init; } = "QX_JEFE";

    public string Modulo { get; init; } = "QX";

    public string Emisor { get; init; } = "hospital-seguridad";

    public string Audiencia { get; init; } = "hospital-api";

    public bool ConHs256 { get; init; }

    /// <summary>Segundos desde la hora de las pruebas en que se emitió; vale una hora.</summary>
    public int EmitidoHaceSegundos { get; init; }

    public const string ClientId = "qx-web";

    /// <summary>Secreto falso, solo de las pruebas.</summary>
    public const string SecretoCliente = "secreto-de-prueba-de-la-aplicacion";

    public static SecurityKey LlavePublica => Llave;

    /// <summary>El personalUuid de un usuario de prueba: siempre el mismo para el mismo nombre.</summary>
    public static string Personal(string usuario) => new Guid(MD5.HashData(Encoding.UTF8.GetBytes(usuario))).ToString();

    public string Firmar()
    {
        var desde = Ahora.AddSeconds(-EmitidoHaceSegundos);
        var claims = new Dictionary<string, object>
        {
            ["sub"] = Sujeto,
            ["rol"] = UnoOVarios(Rol),
            ["modulo"] = UnoOVarios(Modulo),
        };
        if (PersonalUuid is not null)
        {
            claims["personalUuid"] = PersonalUuid;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Emisor,
            Audience = Audiencia,
            Claims = claims,
            IssuedAt = desde,
            NotBefore = desde,
            Expires = desde.AddHours(1),
            SigningCredentials = ConHs256
                ? new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(LlaveHs256)), SecurityAlgorithms.HmacSha256)
                : new SigningCredentials(Llave, SecurityAlgorithms.RsaSha256),
        });
    }

    /// <summary>La API de pruebas valida con la llave de prueba y no descarga nada.</summary>
    public static void Configurar(IWebHostBuilder builder)
    {
        builder.UseSetting("Seguridad:Url", "https://seguridad.pruebas");
        builder.UseSetting("Seguridad:ClientId", ClientId);
        builder.UseSetting("Seguridad:ClientSecret", SecretoCliente);
        builder.ConfigureTestServices(servicios =>
        {
            servicios.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, opciones =>
            {
                opciones.ConfigurationManager = null;
                opciones.Configuration = new OpenIdConnectConfiguration();
                opciones.TokenValidationParameters.IssuerSigningKey = Llave;
            });
            servicios.AddHttpClient(ClienteDeSeguridad).ConfigurePrimaryHttpMessageHandler(() => new SeguridadFalsa());
        });
    }

    private static object UnoOVarios(string valores) => valores.Split(',') is [var unico] ? unico : valores.Split(',');
}
