namespace Quirofano.Api.Domain.POCOS;

/// <summary>
/// Documento que se guarda en el expediente del paciente (ENV-002). Contenido es el objeto que
/// define cada tipo; Expediente lo guarda como viene.
/// </summary>
public sealed record DocumentoClinico(
    string TipoDocumento, string FolioReferencia, Guid PacienteUuid, Guid AutorPersonalUuid, DateTime FechaHora, object Contenido);

/// <summary>contenido de la nota anestésica (ENV-002, QX-08.1).</summary>
public sealed record NotaAnestesica(
    string TipoAnestesia, int ClasificacionAsa, DateTime HoraInicio, DateTime? HoraFin, List<MedicamentoNota> Medicamentos, List<EventoNota> Eventos);

public sealed record MedicamentoNota(string Nombre, string Dosis, string Via);

public sealed record EventoNota(DateTime Hora, string Descripcion);

/// <summary>contenido de una incidencia (ENV-002, QX-14.1).</summary>
public sealed record IncidenciaContenido(string TipoIncidencia, string Descripcion, DateTime FechaHora);

/// <summary>contenido de la nota postoperatoria (ENV-002, QX-09.1).</summary>
public sealed record NotaPostoperatoriaContenido(
    string ProcedimientoRealizado,
    string Hallazgos,
    int SangradoMl,
    string Complicaciones,
    List<string> PiezasPatologia,
    bool CuentaGasasCorrecta,
    bool CuentaInstrumentalCorrecta,
    List<DiagnosticoNota> Diagnosticos);

/// <summary>Diagnóstico con el formato de Expediente (ENV-002).</summary>
public sealed record DiagnosticoNota(string CodigoCie10, string Descripcion, string Tipo, string Certeza);
