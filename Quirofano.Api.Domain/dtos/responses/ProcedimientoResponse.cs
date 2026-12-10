namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Procedimiento del catálogo con su duración estándar (REC-001, QX-03.2).</summary>
public sealed record ProcedimientoResponse(string ClaveProcedimiento, string Nombre, string Especialidad, int DuracionMinutos);
