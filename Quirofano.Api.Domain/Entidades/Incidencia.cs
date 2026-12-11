using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Una incidencia de una cirugía que quedó documentada en Expediente (QX-14.1).</summary>
public sealed class Incidencia
{
    public const string Tabla = "incidencias_cirugia";

    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaNumero = new("numero", DbType.Int32, 4);
    public static readonly Columna ColumnaTipo = new("tipo", DbType.String, 20);
    public static readonly Columna ColumnaDescripcion = new("descripcion", DbType.String, 500);
    public static readonly Columna ColumnaOcurrioEn = new("ocurrio_en", DbType.DateTime2, 8);
    public static readonly Columna ColumnaAutorUuid = new("autor_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioDocumento = new("folio_documento", DbType.String, 60);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    public Guid Clave { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    /// <summary>Consecutivo de la incidencia dentro de su cirugía.</summary>
    public int Numero { get; init; }

    public string Tipo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    public DateTime OcurrioEn { get; init; }

    public Guid AutorUuid { get; init; }

    public string FolioDocumento { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
