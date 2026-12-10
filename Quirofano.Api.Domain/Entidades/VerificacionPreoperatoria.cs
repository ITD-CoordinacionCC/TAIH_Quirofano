using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Verificación preoperatoria registrada (QX-06.5 a QX-06.7).</summary>
public sealed class VerificacionPreoperatoria
{
    public const string Tabla = "verificaciones_preoperatorias";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaResultado = new("resultado", DbType.String, 15);
    public static readonly Columna ColumnaMotivo = new("motivo", DbType.String, 500);
    public static readonly Columna ColumnaIdentidad = new("identidad", DbType.String, 15);
    public static readonly Columna ColumnaResumenClinico = new("resumen_clinico", DbType.String, 15);
    public static readonly Columna ColumnaSangre = new("sangre", DbType.String, 15);
    public static readonly Columna ColumnaSangreDisponible = new("sangre_disponible", DbType.Int32, 4);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Resultado { get; init; } = string.Empty;

    public string? Motivo { get; init; }

    public string Identidad { get; init; } = string.Empty;

    public string ResumenClinico { get; init; } = string.Empty;

    public string Sangre { get; init; } = string.Empty;

    public int? SangreDisponible { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
