using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

/// <summary>Un pedido de medicamentos que recibió Farmacia (QX-22.1).</summary>
public sealed class DespachoFarmacia
{
    public const string Tabla = "despachos_farmacia";
    public const string SecuenciaFolio = "despachos_folio_seq";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaCirugiaId = new("cirugia_id", DbType.Int64, 8);
    public static readonly Columna ColumnaFolioReferencia = new("folio_referencia", DbType.String, 30);
    public static readonly Columna ColumnaFolioDespacho = new("folio_despacho", DbType.String, 60);
    public static readonly Columna ColumnaEstadoFarmacia = new("estado_farmacia", DbType.String, 20);
    public static readonly Columna ColumnaAnestesiologoUuid = new("anestesiologo_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaAlergiasValidadas = new("alergias_validadas", DbType.Boolean, 1);
    public static readonly Columna ColumnaResponsable = new("responsable", DbType.String, 60);
    public static readonly Columna ColumnaSolicitadoEn = new("solicitado_en", DbType.DateTime2, 8);

    public Guid Clave { get; init; }

    /// <summary>Interno: nunca sale de la API.</summary>
    public long CirugiaId { get; init; }

    public string FolioReferencia { get; init; } = string.Empty;

    public string FolioDespacho { get; init; } = string.Empty;

    public string EstadoFarmacia { get; init; } = string.Empty;

    public Guid AnestesiologoUuid { get; init; }

    public bool AlergiasValidadas { get; init; }

    public string Responsable { get; init; } = string.Empty;

    public DateTime SolicitadoEn { get; init; }

    public List<MedicamentoDespacho> Medicamentos { get; init; } = [];
}

/// <summary>Un medicamento del pedido a Farmacia.</summary>
public sealed class MedicamentoDespacho
{
    public const string Tabla = "despacho_medicamentos";

    public static readonly Columna ColumnaDespachoId = new("despacho_id", DbType.Int64, 8);
    public static readonly Columna ColumnaClaveMedicamento = new("clave_medicamento", DbType.String, 30);
    public static readonly Columna ColumnaDosis = new("dosis", DbType.String, 50);
    public static readonly Columna ColumnaVia = new("via_administracion", DbType.String, 30);
    public static readonly Columna ColumnaCantidad = new("cantidad", DbType.Int32, 4);

    public string ClaveMedicamento { get; init; } = string.Empty;

    public string Dosis { get; init; } = string.Empty;

    public string ViaAdministracion { get; init; } = string.Empty;

    public int Cantidad { get; init; }
}
