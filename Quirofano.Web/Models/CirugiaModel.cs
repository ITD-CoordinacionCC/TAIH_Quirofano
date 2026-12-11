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
    string? FolioReservaCama,
    List<CirugiaRetrasadaModel> Retrasadas);

/// <summary>Una cirugía que se recorrió para que entrara una emergencia, con su nuevo horario (QX-21.2).</summary>
public sealed record CirugiaRetrasadaModel(string FolioCirugia, DateTime InicioProgramado, DateTime FinProgramado);
