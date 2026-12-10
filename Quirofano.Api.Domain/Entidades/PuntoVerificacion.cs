using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Punto que contestó el encargado en una verificación (QX-06.9).</summary>
public sealed class PuntoVerificacion
{
    public const string Tabla = "puntos_verificacion";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaVerificacionId = new("verificacion_id", DbType.Int64, 8);
    public static readonly Columna ColumnaPunto = new("punto", DbType.String, 40);
    public static readonly Columna ColumnaCumplido = new("cumplido", DbType.Boolean, 1);

    public string Punto { get; init; } = string.Empty;

    public bool Cumplido { get; init; }
}
