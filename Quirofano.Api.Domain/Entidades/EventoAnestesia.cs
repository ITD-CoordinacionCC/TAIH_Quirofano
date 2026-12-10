using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Evento durante la anestesia, con su hora (QX-08.1).</summary>
public sealed class EventoAnestesia
{
    public const string Tabla = "eventos_anestesia";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaAnestesiaId = new("anestesia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaHora = new("hora", DbType.DateTime2, 8);
    public static readonly Columna ColumnaDescripcion = new("descripcion", DbType.String, 500);

    public DateTime Hora { get; init; }

    public string Descripcion { get; init; } = string.Empty;
}
