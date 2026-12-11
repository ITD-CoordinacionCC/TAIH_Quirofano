namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// Cirugía programada (QX-03.1). folioReservaCama va en null si el paciente ya estaba hospitalizado.
/// retrasadas: las cirugías que se recorrieron para que entrara una emergencia (QX-21.2); [] si ninguna.
/// </summary>
public sealed record CirugiaProgramadaResponse(
    string FolioCirugia,
    string FolioSolicitud,
    string Estado,
    string ClaveSala,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    int DuracionMinutos,
    string? FolioBancoSangre,
    string? FolioReservaCama,
    List<CirugiaRetrasadaResponse> Retrasadas);

/// <summary>Una cirugía recorrida por la emergencia, con su nuevo horario (QX-21.2).</summary>
public sealed record CirugiaRetrasadaResponse(string FolioCirugia, DateTime InicioProgramado, DateTime FinProgramado);
