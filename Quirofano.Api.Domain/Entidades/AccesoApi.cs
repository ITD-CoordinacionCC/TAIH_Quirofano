using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Una petición que recibió la API, aceptada o rechazada (REC-003).</summary>
public sealed record AccesoApi
{
    public const string Tabla = "bitacora_accesos";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaFecha = new("fecha", DbType.DateTime2, 8);
    public static readonly Columna ColumnaUsuario = new("usuario", DbType.String, 60);
    public static readonly Columna ColumnaRol = new("rol", DbType.String, 40);
    public static readonly Columna ColumnaMetodo = new("metodo", DbType.String, 10);
    public static readonly Columna ColumnaRuta = new("ruta", DbType.String, 200);
    public static readonly Columna ColumnaCodigoRespuesta = new("codigo_respuesta", DbType.Int32, 4);
    public static readonly Columna ColumnaIp = new("ip", DbType.String, 45);

    public DateTime Fecha { get; init; }

    /// <summary>El sub del token; null si la petición no trae un token válido.</summary>
    public string? Usuario { get; init; }

    /// <summary>
    /// Los roles de Quirófano del token separados por coma, o SERVICIO; null si no trae ninguno o
    /// no es válido.
    /// </summary>
    public string? Rol { get; init; }

    public string Metodo { get; init; } = string.Empty;

    /// <summary>Solo la ruta, sin el query string.</summary>
    public string Ruta { get; init; } = string.Empty;

    public int CodigoRespuesta { get; init; }

    public string? Ip { get; init; }
}
