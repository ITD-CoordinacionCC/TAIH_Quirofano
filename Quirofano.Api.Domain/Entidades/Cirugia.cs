using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Columnas de cirugias que usa el acceso a la sala (QX-01.6).</summary>
public static class Cirugia
{
    public const string Tabla = "cirugias";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaFolio = new("folio", DbType.String, 20);
    public static readonly Columna ColumnaSalaId = new("sala_id", DbType.Int64, 8);
    public static readonly Columna ColumnaEstado = new("estado", DbType.String, 15);
}
