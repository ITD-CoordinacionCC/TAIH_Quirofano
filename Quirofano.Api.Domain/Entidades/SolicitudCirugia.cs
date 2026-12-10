using System.Data;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.Entidades;

public sealed class SolicitudCirugia
{
    public const string Tabla = "solicitudes_cirugia";
    public const string SecuenciaFolio = "solicitudes_folio_seq";

    public static readonly Columna ColumnaId = new("id", DbType.Int64, 8);
    public static readonly Columna ColumnaClave = new("clave", DbType.Guid, 16);
    public static readonly Columna ColumnaFolio = new("folio", DbType.String, 20);
    public static readonly Columna ColumnaModuloOrigen = new("modulo_origen", DbType.String, 3);
    public static readonly Columna ColumnaFolioReferencia = new("folio_referencia", DbType.String, 30);
    public static readonly Columna ColumnaClaveOrigen = new("clave_origen", DbType.Guid, 16);
    public static readonly Columna ColumnaPacienteUuid = new("paciente_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaMedicoSolicitanteUuid = new("medico_solicitante_uuid", DbType.Guid, 16);
    public static readonly Columna ColumnaProcedimientoId = new("procedimiento_id", DbType.Int64, 8);
    public static readonly Columna ColumnaDiagnostico = new("diagnostico", DbType.String, 500);
    public static readonly Columna ColumnaCie10 = new("cie10", DbType.String, 10);
    public static readonly Columna ColumnaTipoCirugia = new("tipo_cirugia", DbType.String, 10);
    public static readonly Columna ColumnaEdadPaciente = new("edad_paciente", DbType.Int16, 2);
    public static readonly Columna ColumnaPacienteEmbarazada = new("paciente_embarazada", DbType.Boolean, 1);
    public static readonly Columna ColumnaRequiereSangre = new("requiere_sangre", DbType.Boolean, 1);
    public static readonly Columna ColumnaComponenteSangre = new("componente_sangre", DbType.String, 25);
    public static readonly Columna ColumnaUnidadesSangre = new("unidades_sangre", DbType.Int16, 2);
    public static readonly Columna ColumnaEstado = new("estado", DbType.String, 10);
    public static readonly Columna ColumnaMotivoRechazo = new("motivo_rechazo", DbType.String, 500);
    public static readonly Columna ColumnaFechaSolicitud = new("fecha_solicitud", DbType.DateTime2, 8);

    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string ModuloOrigen { get; init; } = string.Empty;

    public string FolioReferencia { get; init; } = string.Empty;

    public Guid? ClaveOrigen { get; init; }

    public Guid PacienteUuid { get; init; }

    public Guid? MedicoSolicitanteUuid { get; init; }

    public long ProcedimientoId { get; init; }

    public string ClaveProcedimiento { get; init; } = string.Empty;

    public string Procedimiento { get; init; } = string.Empty;

    public string Diagnostico { get; init; } = string.Empty;

    public string Cie10 { get; init; } = string.Empty;

    public string TipoCirugia { get; init; } = string.Empty;

    public short? EdadPaciente { get; init; }

    public bool? PacienteEmbarazada { get; init; }

    public bool RequiereSangre { get; init; }

    public string? ComponenteSangre { get; init; }

    public short? UnidadesSangre { get; init; }

    public string Estado { get; init; } = string.Empty;

    public string? MotivoRechazo { get; init; }

    public DateTime FechaSolicitud { get; init; }

    /// <summary>Duración estándar de su procedimiento (QX-03.2).</summary>
    public short DuracionMinutos { get; init; }

    public List<SangreEstabilizacion> SangreEstabilizacion { get; } = [];
}
