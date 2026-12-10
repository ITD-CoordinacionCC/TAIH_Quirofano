using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

public sealed class Sala
{
    public const string Tabla = "salas";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveSala = new("clave_sala", DbType.String, 10);
    public static readonly Columna ColumnaNombre = new("nombre", DbType.String, 80);
    public static readonly Columna ColumnaTipo = new("tipo", DbType.String, 25);
    public static readonly Columna ColumnaEstado = new("estado", DbType.String, 20);

    public string ClaveSala { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string Tipo { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;
}
