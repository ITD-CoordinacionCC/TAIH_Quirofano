using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Medicamento administrado durante la anestesia (QX-08.1).</summary>
public sealed class MedicamentoAnestesia
{
    public const string Tabla = "medicamentos_anestesia";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaAnestesiaId = new("anestesia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaNombre = new("nombre", DbType.String, 100);
    public static readonly Columna ColumnaDosis = new("dosis", DbType.String, 50);
    public static readonly Columna ColumnaVia = new("via", DbType.String, 30);

    public string Nombre { get; init; } = string.Empty;

    public string Dosis { get; init; } = string.Empty;

    public string Via { get; init; } = string.Empty;
}
