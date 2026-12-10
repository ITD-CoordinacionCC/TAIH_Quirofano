namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Cirugía programada (QX-03.1). folioReservaCama va en null si el paciente ya estaba hospitalizado.</summary>
public sealed record CirugiaProgramadaResponse(
    string FolioCirugia,
    string FolioSolicitud,
    string Estado,
    string ClaveSala,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    int DuracionMinutos,
    string? FolioBancoSangre,
    string? FolioReservaCama);
