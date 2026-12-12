using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Encargado asignado a la verificación (QX-06.1).</summary>
public sealed record EncargadoVerificacionResponse(string FolioCirugia, string Encargado);

/// <summary>Integrante del equipo que puede ser el encargado.</summary>
public sealed record CandidatoEncargadoResponse(Guid PersonalUuid, string NombreCompleto, string Rol);

/// <summary>
/// La verificación de una cirugía: su encargado, los puntos a contestar, lo que respondieron los
/// otros módulos (solo mientras está programada; si no, null) y la última verificación registrada.
/// </summary>
public sealed record VerificacionPreoperatoriaResponse(
    string FolioCirugia,
    string EstadoCirugia,
    string? Encargado,
    List<CandidatoEncargadoResponse> Candidatos,
    List<string> Puntos,
    Antecedentes? Antecedentes,
    VerificacionRegistradaResponse? UltimaVerificacion);

/// <summary>Verificación registrada (QX-06.5 a QX-06.7) y el estado en que dejó la cirugía.</summary>
public sealed record VerificacionRegistradaResponse(
    string FolioCirugia,
    string Resultado,
    string? Motivo,
    string EstadoCirugia,
    string Identidad,
    string ResumenClinico,
    string Sangre,
    int? SangreDisponible,
    List<PuntoVerificacionResponse> Puntos,
    string Responsable,
    DateTime RegistradaEn);

public sealed record PuntoVerificacionResponse(string Punto, bool Cumplido);

/// <summary>Al registrar, además de lo guardado se regresa lo que respondieron los otros módulos.</summary>
public sealed record VerificacionResultadoResponse(VerificacionRegistradaResponse Verificacion, Antecedentes Antecedentes);

/// <summary>ultimoMovimiento de la cirugía en la consulta de la solicitud (REC-001).</summary>
public sealed record MovimientoResponse(string Tipo, string Motivo, DateTime Fecha);
