using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Estudio de imagen pedido a Imagenología durante la cirugía, con el folio que dio (QX-12.1).</summary>
public sealed class EstudioImagen
{
    public const string Tabla = "estudios_imagen";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaEstudio = new("estudio", DbType.String, 25);
    public static readonly Columna ColumnaIndicaciones = new("indicaciones", DbType.String, 250);
    public static readonly Columna ColumnaCirujanoUuid = new("cirujano_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioImagenologia = new("folio_imagenologia", DbType.String, 40);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaSolicitadoEn = new("solicitado_en", DbType.DateTime2, 8);

    /// <summary>claveOrigen del pedido en Imagenología (ENV-016).</summary>
    public Guid Clave { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Estudio { get; init; } = string.Empty;

    /// <summary>Lo que escribió el cirujano, sin la sala que se agrega al mandarlo.</summary>
    public string Indicaciones { get; init; } = string.Empty;

    public Guid CirujanoUuid { get; init; }

    public string FolioImagenologia { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime SolicitadoEn { get; init; }
}
