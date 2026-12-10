namespace Quirofano.Api.Domain.POCOS;

/// <summary>Lo que respondieron Trabajo Social, Expediente y Banco de Sangre para la verificación (QX-06.2 a QX-06.4).</summary>
public sealed record Antecedentes(IdentidadConsultada Identidad, ResumenConsultado ResumenClinico, SangreConsultada Sangre);

/// <summary>QX-06.2: Estado es CONFIRMADO (200), NO_ENCONTRADO (404) o NO_VERIFICADO (sin respuesta).</summary>
public sealed record IdentidadConsultada(string Estado, IdentidadPaciente? Paciente);

/// <summary>QX-06.3: Estado es CONFIRMADO (200), NO_ENCONTRADO (404) o NO_VERIFICADO (sin respuesta).</summary>
public sealed record ResumenConsultado(string Estado, ResumenClinico? Resumen);

/// <summary>QX-06.4: Estado es CONFIRMADO, NO_VERIFICADO o NO_REQUERIDO si la cirugía no pide sangre.</summary>
public sealed record SangreConsultada(string Estado, string? Componente, int? Disponibles);

/// <summary>Identidad del paciente según Trabajo Social (ENV-003).</summary>
public sealed record IdentidadPaciente(string? NombreCompleto, string? Curp, List<Consentimiento> Consentimientos);

public sealed record Consentimiento(string? Tipo, bool? Firmado, DateTime? FechaFirma, string? Firmante);

/// <summary>Resumen clínico según Expediente (ENV-001).</summary>
public sealed record ResumenClinico(
    string? GrupoSanguineo, string? Rh, List<Alergia> Alergias, List<Diagnostico> Diagnosticos, List<Medicamento> MedicamentosActuales);

public sealed record Alergia(string? Sustancia, string? Reaccion, string? Gravedad);

public sealed record Diagnostico(string? CodigoCie10, string? Descripcion, string? Fecha);

public sealed record Medicamento(string? ClaveMedicamento, string? Nombre, string? Dosis);

/// <summary>Consulta de disponibilidad a Banco de Sangre (ENV-005); grupo y Rh van juntos o no van.</summary>
public sealed record ConsultaDisponibilidad(string Componente, string? Grupo, string? Rh);
