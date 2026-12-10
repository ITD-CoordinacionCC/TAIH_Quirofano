using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Pieza enviada a patología, de la nota postoperatoria (QX-09.1).</summary>
public sealed class PiezaPatologia
{
    public const string Tabla = "piezas_patologia";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaNotaId = new("nota_id", DbType.Int64, 8);
    public static readonly Columna ColumnaDescripcion = new("descripcion", DbType.String, 200);

    public string Descripcion { get; init; } = string.Empty;
}
