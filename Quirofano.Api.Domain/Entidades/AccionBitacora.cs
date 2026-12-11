using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Una acción de la bitácora del quirófano (QX-15.1).</summary>
public sealed record AccionBitacora
{
    public const string Tabla = "bitacora_acciones";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaTipo = new("tipo", DbType.String, 20);
    public static readonly Columna ColumnaSalaId = new("sala_id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveArticulo = new("clave_articulo", DbType.String, 30);
    public static readonly Columna ColumnaEquipoId = new("equipo_id", DbType.Int64, 8);
    public static readonly Columna ColumnaObservaciones = new("observaciones", DbType.String, 200);
    public static readonly Columna ColumnaEstadoResultante = new("estado_resultante", DbType.String, 20);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    public Guid Clave { get; init; }

    public string Tipo { get; init; } = string.Empty;

    /// <summary>Interno: nunca sale de la API.</summary>
    public long? SalaId { get; init; }

    public string? ClaveArticulo { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long? EquipoId { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>El estado en que quedó la sala o el equipo; null en la esterilización.</summary>
    public string? EstadoResultante { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
