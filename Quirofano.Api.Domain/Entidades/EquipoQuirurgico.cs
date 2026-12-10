using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Columnas de equipo_quirurgico que usa el acceso a la sala (QX-01.6).</summary>
public static class EquipoQuirurgico
{
    public const string Tabla = "equipo_quirurgico";

    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaPersonalUuid = new("personal_uuid", DbType.Guid, 16);
}
