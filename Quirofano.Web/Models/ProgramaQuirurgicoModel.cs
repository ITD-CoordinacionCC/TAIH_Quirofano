namespace Quirofano.Web.Models;

/// <summary>Las cirugías del día, filtradas por sala y estado (QX-19.1).</summary>
public sealed record ProgramaQuirurgicoModel(DateOnly Fecha, string? ClaveSala, string? Estado, List<CirugiaProgramaModel> Cirugias);

public sealed record CirugiaProgramaModel(
    string FolioCirugia,
    string ClaveSala,
    string Procedimiento,
    string TipoCirugia,
    Guid PacienteUuid,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string Estado);
