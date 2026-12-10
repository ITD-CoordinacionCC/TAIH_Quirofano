using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Columnas del catálogo de procedimientos que usa la solicitud (QX-02.3).</summary>
public static class Procedimiento
{
    public const string Tabla = "procedimientos";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveProcedimiento = new("clave_procedimiento", DbType.String, 15);
    public static readonly Columna ColumnaNombre = new("nombre", DbType.String, 150);
}
