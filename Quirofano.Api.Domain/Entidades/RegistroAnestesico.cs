using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Registro anestésico de una cirugía (QX-08.1).</summary>
public sealed class RegistroAnestesico
{
    public const string Tabla = "anestesias";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaTipoAnestesia = new("tipo_anestesia", DbType.String, 10);
    public static readonly Columna ColumnaClasificacionAsa = new("clasificacion_asa", DbType.Int16, 2);
    public static readonly Columna ColumnaHoraInicio = new("hora_inicio", DbType.DateTime2, 8);
    public static readonly Columna ColumnaHoraFin = new("hora_fin", DbType.DateTime2, 8);
    public static readonly Columna ColumnaAnestesiologoUuid = new("anestesiologo_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioDocumento = new("folio_documento", DbType.String, 40);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string TipoAnestesia { get; init; } = string.Empty;

    public short ClasificacionAsa { get; init; }

    public DateTime HoraInicio { get; init; }

    public DateTime? HoraFin { get; init; }

    public Guid AnestesiologoUuid { get; init; }

    public string FolioDocumento { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }
}
