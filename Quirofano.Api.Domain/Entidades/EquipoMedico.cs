using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Una pieza de equipo, por su número de inventario de Almacén (QX-15.4).</summary>
public sealed class EquipoMedico
{
    public const string Tabla = "equipos_medicos";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaNumeroInventario = new("numero_inventario", DbType.String, 14);
    public static readonly Columna ColumnaClaveArticulo = new("clave_articulo", DbType.String, 30);
    public static readonly Columna ColumnaEstado = new("estado", DbType.String, 20);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string NumeroInventario { get; init; } = string.Empty;

    public string ClaveArticulo { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;
}
