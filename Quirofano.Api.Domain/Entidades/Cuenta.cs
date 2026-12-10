using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

public sealed class Cuenta
{
    public const string Tabla = "cuentas";
    public const int SecretoLongitudMaxima = 72;

    public static readonly Columna ColumnaClientId = new("client_id", DbType.String, 60);
    public static readonly Columna ColumnaSecretHash = new("secret_hash", DbType.String, 60);
    public static readonly Columna ColumnaRol = new("rol", DbType.String, 20);
    public static readonly Columna ColumnaModulo = new("modulo", DbType.String, 3);
    public static readonly Columna ColumnaActiva = new("activa", DbType.Boolean, 1);

    public string ClientId { get; init; } = string.Empty;

    public string Rol { get; init; } = string.Empty;

    public string? Modulo { get; init; }
}
