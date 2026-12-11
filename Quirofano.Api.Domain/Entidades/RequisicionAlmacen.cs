using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Un pedido de reposición que recibió Almacén (QX-18.1).</summary>
public sealed class RequisicionAlmacen
{
    public const string Tabla = "requisiciones_almacen";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaSolicitanteUuid = new("solicitante_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioAlmacen = new("folio_almacen", DbType.String, 60);
    public static readonly Columna ColumnaEstadoAlmacen = new("estado_almacen", DbType.String, 20);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    /// <summary>claveOrigen en Almacén (ENV-011).</summary>
    public Guid Clave { get; init; }

    public Guid SolicitanteUuid { get; init; }

    public string FolioAlmacen { get; init; } = string.Empty;

    public string EstadoAlmacen { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }

    public List<ArticuloRequisicion> Articulos { get; init; } = [];
}

/// <summary>Un artículo del pedido de reposición.</summary>
public sealed class ArticuloRequisicion
{
    public const string Tabla = "requisicion_articulos";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaRequisicionId = new("requisicion_id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveArticulo = new("clave_articulo", DbType.String, 30);
    public static readonly Columna ColumnaCantidad = new("cantidad", DbType.Int32, 4);
    public static readonly Columna ColumnaUnidad = new("unidad", DbType.String, 15);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long RequisicionId { get; init; }

    public string ClaveArticulo { get; init; } = string.Empty;

    public int Cantidad { get; init; }

    public string Unidad { get; init; } = string.Empty;
}
