using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Reprogramación, suspensión o retraso de una cirugía: el ultimoMovimiento de REC-001.</summary>
public sealed class MovimientoCirugia
{
    public const string Tabla = "movimientos_cirugia";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaTipo = new("tipo", DbType.String, 15);
    public static readonly Columna ColumnaMotivo = new("motivo", DbType.String, 500);
    public static readonly Columna ColumnaFecha = new("fecha", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Tipo { get; init; } = string.Empty;

    public string Motivo { get; init; } = string.Empty;

    public DateTime Fecha { get; init; }
}
