using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Consumo de material, medicamento o una unidad de sangre en la cirugía (QX-10.1).</summary>
public sealed class ConsumoCirugia
{
    public const string Tabla = "consumos_cirugia";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaTipo = new("tipo", DbType.String, 15);
    public static readonly Columna ColumnaClaveArticulo = new("clave_articulo", DbType.String, 30);
    public static readonly Columna ColumnaDescripcion = new("descripcion", DbType.String, 100);
    public static readonly Columna ColumnaCantidad = new("cantidad", DbType.Int16, 2);
    public static readonly Columna ColumnaFolioEntrega = new("folio_entrega", DbType.String, 40);
    public static readonly Columna ColumnaUnidadUid = new("unidad_uid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioAlmacen = new("folio_almacen", DbType.String, 60);
    public static readonly Columna ColumnaCirculanteUuid = new("circulante_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradoEn = new("registrado_en", DbType.DateTime2, 8);

    /// <summary>claveOrigen en Almacén (ENV-012) o idOperacionOrigen en Banco de Sangre (ENV-009).</summary>
    public Guid Clave { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Tipo { get; init; } = string.Empty;

    public string? ClaveArticulo { get; init; }

    public string? Descripcion { get; init; }

    public short Cantidad { get; init; }

    public string? FolioEntrega { get; init; }

    public Guid? UnidadUid { get; init; }

    public string? FolioAlmacen { get; init; }

    public Guid CirculanteUuid { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradoEn { get; init; }
}
