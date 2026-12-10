using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Conteo de gasas e instrumental de la cirugía (QX-07.5).</summary>
public sealed class ConteoQuirurgico
{
    public const string Tabla = "conteos_quirurgicos";

    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaGasasEntregadas = new("gasas_entregadas", DbType.Int16, 2);
    public static readonly Columna ColumnaGasasContadas = new("gasas_contadas", DbType.Int16, 2);
    public static readonly Columna ColumnaInstrumentalEntregado = new("instrumental_entregado", DbType.Int16, 2);
    public static readonly Columna ColumnaInstrumentalContado = new("instrumental_contado", DbType.Int16, 2);
    public static readonly Columna ColumnaInstrumentalNoUtilizado = new("instrumental_no_utilizado", DbType.Int16, 2);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradoEn = new("registrado_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public short GasasEntregadas { get; init; }

    public short GasasContadas { get; init; }

    public short InstrumentalEntregado { get; init; }

    public short InstrumentalContado { get; init; }

    public short InstrumentalNoUtilizado { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradoEn { get; init; }

    /// <summary>QX-07.6: la cuenta es correcta si se contó todo lo que se entregó.</summary>
    public bool CuentaCorrecta => GasasContadas == GasasEntregadas && InstrumentalContado == InstrumentalEntregado;
}
