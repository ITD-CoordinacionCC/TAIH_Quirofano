using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Entrega del paciente a Piso al terminar la cirugía (QX-13.1).</summary>
public sealed class EntregaRecuperacion
{
    public const string Tabla = "entregas_recuperacion";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaFolioIngreso = new("folio_ingreso", DbType.String, 30);
    public static readonly Columna ColumnaTipoAnestesia = new("tipo_anestesia", DbType.String, 10);
    public static readonly Columna ColumnaIndicaciones = new("indicaciones", DbType.String, 500);
    public static readonly Columna ColumnaEntregadoPorUuid = new("entregado_por_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaHoraSalidaSala = new("hora_salida_sala", DbType.DateTime2, 8);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string FolioIngreso { get; init; } = string.Empty;

    public string TipoAnestesia { get; init; } = string.Empty;

    public string Indicaciones { get; init; } = string.Empty;

    public Guid EntregadoPorUuid { get; init; }

    public DateTime HoraSalidaSala { get; init; }

    public string Responsable { get; init; } = string.Empty;
}
