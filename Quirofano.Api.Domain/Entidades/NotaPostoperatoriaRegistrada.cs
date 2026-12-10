using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Nota postoperatoria de una cirugía (QX-09.1); las cuentas salen del conteo (QX-07.5).</summary>
public sealed class NotaPostoperatoriaRegistrada
{
    public const string Tabla = "notas_postoperatorias";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaProcedimientoRealizado = new("procedimiento_realizado", DbType.String, 150);
    public static readonly Columna ColumnaHallazgos = new("hallazgos", DbType.String, 1000);
    public static readonly Columna ColumnaSangradoMl = new("sangrado_ml", DbType.Int32, 4);
    public static readonly Columna ColumnaComplicaciones = new("complicaciones", DbType.String, 500);
    public static readonly Columna ColumnaCirujanoUuid = new("cirujano_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioDocumento = new("folio_documento", DbType.String, 40);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string ProcedimientoRealizado { get; init; } = string.Empty;

    public string Hallazgos { get; init; } = string.Empty;

    public int SangradoMl { get; init; }

    public string Complicaciones { get; init; } = string.Empty;

    public Guid CirujanoUuid { get; init; }

    public string FolioDocumento { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
