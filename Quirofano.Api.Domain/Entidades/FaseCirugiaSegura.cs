using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Fase registrada de la lista de cirugía segura (QX-07).</summary>
public sealed class FaseCirugiaSegura
{
    public const string Tabla = "fases_cirugia_segura";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaFase = new("fase", DbType.String, 16);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Fase { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
