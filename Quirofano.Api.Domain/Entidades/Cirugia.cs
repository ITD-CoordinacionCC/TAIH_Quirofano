using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Cirugía programada a partir de una solicitud (QX-03).</summary>
public sealed class Cirugia
{
    public const string Tabla = "cirugias";

    /// <summary>Consecutivo de las incidencias de la cirugía (QX-14).</summary>
    public static readonly Columna ColumnaUltimoNumeroIncidencia = new("ultimo_numero_incidencia", DbType.Int32, 4);
    public const string SecuenciaFolio = "cirugias_folio_seq";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaFolio = new("folio", DbType.String, 20);
    public static readonly Columna ColumnaSalaId = new("sala_id", DbType.Int64, 8);
    public static readonly Columna ColumnaEstado = new("estado", DbType.String, 15);
    public static readonly Columna ColumnaEncargadoVerificacion = new("encargado_verificacion", DbType.String, 60);
    public static readonly Columna ColumnaSolicitudId = new("solicitud_id", DbType.Int64, 8);
    public static readonly Columna ColumnaInicioProgramado = new("inicio_programado", DbType.DateTime2, 8);
    public static readonly Columna ColumnaFinProgramado = new("fin_programado", DbType.DateTime2, 8);
    public static readonly Columna ColumnaFolioBancoSangre = new("folio_banco_sangre", DbType.String, 40);
    public static readonly Columna ColumnaFolioReservaCama = new("folio_reserva_cama", DbType.String, 30);
    public static readonly Columna ColumnaMotivoCancelacion = new("motivo_cancelacion", DbType.String, 30);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public long SalaId { get; init; }

    public string ClaveSala { get; init; } = string.Empty;

    public long SolicitudId { get; init; }

    public string Estado { get; init; } = string.Empty;

    public DateTime InicioProgramado { get; init; }

    public DateTime FinProgramado { get; init; }

    public string? FolioBancoSangre { get; set; }

    public string? FolioReservaCama { get; set; }
}
