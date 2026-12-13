using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>
/// Un pedido de reposición (QX-18.1). Sin folio de Almacén y sin rechazo, todavía no se sabe si lo recibió.
/// </summary>
public sealed class RequisicionAlmacen
{
    public const string Tabla = "requisiciones_almacen";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaBorradorId = new("borrador_id", DbType.Guid, 16);
    public static readonly Columna ColumnaSolicitanteUuid = new("solicitante_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaIdAlmacen = new("id_almacen", DbType.Guid, 16);
    public static readonly Columna ColumnaFolioAlmacen = new("folio_almacen", DbType.String, 60);
    public static readonly Columna ColumnaRechazada = new("rechazada", DbType.Boolean, 1);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaRegistradaEn = new("registrada_en", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API. Se conoce al guardarlo.</summary>
    public long Id { get; set; }

    public Guid Clave { get; init; }

    /// <summary>Con el que Almacén reconoce el pedido si se reintenta.</summary>
    public Guid BorradorId { get; init; }

    public Guid SolicitanteUuid { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime RegistradaEn { get; init; }

    public List<ArticuloRequisicion> Articulos { get; init; } = [];
}

/// <summary>Un artículo del pedido de reposición, con su cantidad en unidades base.</summary>
public sealed class ArticuloRequisicion
{
    public const string Tabla = "requisicion_articulos";

    public static readonly Columna ColumnaRequisicionId = new("requisicion_id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveArticulo = new("clave_articulo", DbType.String, 30);
    public static readonly Columna ColumnaCantidad = new("cantidad", DbType.Int32, 4);

    public string ClaveArticulo { get; init; } = string.Empty;

    public int Cantidad { get; init; }
}
