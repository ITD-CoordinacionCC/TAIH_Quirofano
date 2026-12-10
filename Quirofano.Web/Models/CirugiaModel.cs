namespace Quirofano.Web.Models;

/// <summary>Cirugía programada (QX-03.1).</summary>
public sealed record CirugiaModel(
    string FolioCirugia,
    string FolioSolicitud,
    string Estado,
    string ClaveSala,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    int DuracionMinutos,
    string? FolioBancoSangre,
    string? FolioReservaCama);
