namespace Quirofano.Web.Models;

/// <summary>Verificación preoperatoria de una cirugía (QX-06).</summary>
public sealed record VerificacionCirugiaModel(
    string FolioCirugia,
    string EstadoCirugia,
    string? Encargado,
    List<CandidatoModel> Candidatos,
    List<string> Puntos,
    AntecedentesModel? Antecedentes,
    VerificacionRegistradaModel? UltimaVerificacion);

/// <summary>Lo que respondieron Trabajo Social, Expediente y Banco de Sangre (QX-06.2 a QX-06.4).</summary>
public sealed record AntecedentesModel(IdentidadModel Identidad, ResumenModel ResumenClinico, SangreModel Sangre);

public sealed record IdentidadModel(string Estado, PacienteModel? Paciente);

public sealed record PacienteModel(string? NombreCompleto, string? Curp);

public sealed record ResumenModel(string Estado, ResumenClinicoModel? Resumen);

public sealed record ResumenClinicoModel(
    string? GrupoSanguineo, string? Rh, List<AlergiaModel> Alergias, List<DiagnosticoModel> Diagnosticos, List<MedicamentoModel> MedicamentosActuales);

public sealed record AlergiaModel(string? Sustancia, string? Reaccion, string? Gravedad);

public sealed record DiagnosticoModel(string? CodigoCie10, string? Descripcion, string? Fecha);

public sealed record MedicamentoModel(string? Nombre, string? Dosis);

public sealed record SangreModel(string Estado, string? Componente, int? Disponibles);

/// <summary>Verificación registrada (QX-06.5 a QX-06.7).</summary>
public sealed record VerificacionRegistradaModel(
    string FolioCirugia,
    string Resultado,
    string? Motivo,
    string EstadoCirugia,
    string Responsable,
    DateTime RegistradaEn);

/// <summary>Respuesta del registro: la verificación guardada.</summary>
public sealed record VerificacionResultadoModel(VerificacionRegistradaModel Verificacion);

/// <summary>Integrante del equipo que puede ser el encargado.</summary>
public sealed record CandidatoModel(string PersonalUuid, string NombreCompleto, string Rol);

/// <summary>Encargado asignado (QX-06.1).</summary>
public sealed record EncargadoModel(string FolioCirugia, string Encargado);
