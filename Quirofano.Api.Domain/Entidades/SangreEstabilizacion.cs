using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Sangre que el módulo de origen pidió a Banco de Sangre para el paciente (REC-005).</summary>
public sealed class SangreEstabilizacion
{
    public const string Tabla = "solicitudes_sangre_estabilizacion";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaSolicitudId = new("solicitud_id", DbType.Int64, 8);
    public static readonly Columna ColumnaFolioBancoSangre = new("folio_banco_sangre", DbType.String, 40);
    public static readonly Columna ColumnaComponente = new("componente", DbType.String, 25);
    public static readonly Columna ColumnaSolicitadas = new("solicitadas", DbType.Int16, 2);
    public static readonly Columna ColumnaEntregadas = new("entregadas", DbType.Int16, 2);
    public static readonly Columna ColumnaPendientes = new("pendientes", DbType.Int16, 2);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long SolicitudId { get; init; }

    public string FolioBancoSangre { get; init; } = string.Empty;

    public string Componente { get; init; } = string.Empty;

    public short Solicitadas { get; init; }

    public short Entregadas { get; init; }

    public short Pendientes { get; init; }
}
