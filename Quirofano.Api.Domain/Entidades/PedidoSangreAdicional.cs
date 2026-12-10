using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Pedido urgente de sangre durante la cirugía, con su folio de Banco de Sangre (QX-11.1).</summary>
public sealed class PedidoSangreAdicional
{
    public const string Tabla = "pedidos_sangre_adicionales";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaComponente = new("componente", DbType.String, 30);
    public static readonly Columna ColumnaUnidades = new("unidades", DbType.Int16, 2);
    public static readonly Columna ColumnaFolioBancoSangre = new("folio_banco_sangre", DbType.String, 40);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaSolicitadoEn = new("solicitado_en", DbType.DateTime2, 8);

    /// <summary>uidSolicitudOrigen del pedido en Banco de Sangre (ENV-008).</summary>
    public Guid Clave { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string Componente { get; init; } = string.Empty;

    public short Unidades { get; init; }

    public string FolioBancoSangre { get; init; } = string.Empty;

    public string Responsable { get; init; } = string.Empty;

    public DateTime SolicitadoEn { get; init; }
}
