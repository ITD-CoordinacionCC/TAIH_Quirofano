namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>QX-19.1: las cirugías del día, filtradas por sala y estado, en el orden del programa.</summary>
public sealed record ProgramaQuirurgicoResponse(DateOnly Fecha, string? ClaveSala, string? Estado, List<CirugiaProgramaResponse> Cirugias);

public sealed record CirugiaProgramaResponse(
    string FolioCirugia,
    string ClaveSala,
    string Procedimiento,
    string TipoCirugia,
    Guid PacienteUuid,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string Estado);

/// <summary>REC-002, REC-004 y REC-006: una cirugía del programa, con los campos del contrato acordado (v1).</summary>
public sealed record CirugiaProgramaV1Response(
    string FolioCirugia,
    Guid PacienteUuid,
    string ClaveSala,
    string Procedimiento,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string Estado);
