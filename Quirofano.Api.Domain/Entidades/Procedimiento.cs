using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Procedimiento del catálogo con su duración estándar (QX-02.3 y QX-03.2).</summary>
public sealed class Procedimiento
{
    public const string Tabla = "procedimientos";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveProcedimiento = new("clave_procedimiento", DbType.String, 15);
    public static readonly Columna ColumnaNombre = new("nombre", DbType.String, 150);
    public static readonly Columna ColumnaEspecialidad = new("especialidad", DbType.String, 25);
    public static readonly Columna ColumnaDuracionMinutos = new("duracion_minutos", DbType.Int16, 2);

    public string ClaveProcedimiento { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string Especialidad { get; init; } = string.Empty;

    public short DuracionMinutos { get; init; }
}
