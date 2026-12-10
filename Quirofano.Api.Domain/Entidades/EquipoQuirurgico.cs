using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Integrante del equipo quirúrgico de una cirugía (QX-05); el acceso a la sala también lo usa (QX-01.6).</summary>
public sealed class EquipoQuirurgico
{
    public const string Tabla = "equipo_quirurgico";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaPersonalUuid = new("personal_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaRol = new("rol", DbType.String, 15);
    public static readonly Columna ColumnaNombreCompleto = new("nombre_completo", DbType.String, 150);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public Guid PersonalUuid { get; init; }

    public string Rol { get; init; } = string.Empty;

    public string NombreCompleto { get; init; } = string.Empty;
}
