namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// QX-19: el detalle de una cirugía del programa. Solo datos de avance y folios, sin contenido
/// clínico. motivo es un código, nunca un texto, y va en null si la cirugía no está suspendida ni cancelada.
/// </summary>
public sealed record FichaCirugiaResponse(
    string FolioCirugia,
    Guid PacienteUuid,
    string ClaveSala,
    string Procedimiento,
    string TipoCirugia,
    DateTime InicioProgramado,
    DateTime FinProgramado,
    string Estado,
    string? Motivo,
    AvanceCirugiaResponse Avance,
    FoliosCirugiaResponse Folios);

/// <summary>
/// Qué se le ha hecho a la cirugía: los roles que ya tiene el equipo, el encargado de la
/// verificación y su último resultado, las fases de cirugía segura registradas y qué está
/// registrado.
/// </summary>
public sealed record AvanceCirugiaResponse(
    List<string> RolesEquipo,
    string? Encargado,
    string? ResultadoVerificacion,
    List<string> Fases,
    bool ConteoRegistrado,
    bool AnestesiaRegistrada,
    bool NotaRegistrada,
    bool EntregaRegistrada);

/// <summary>
/// Los folios que dieron los otros módulos; en null o [] mientras no existen. Los de documento son
/// los que dio Expediente a la nota postoperatoria, a la anestésica y a las incidencias.
/// </summary>
public sealed record FoliosCirugiaResponse(
    string FolioSolicitud,
    string ModuloOrigen,
    string FolioReferencia,
    string? FolioReservaCama,
    string? FolioIngreso,
    List<string> Sangre,
    List<string> Despachos,
    List<string> EstudiosImagen,
    string? DocumentoNotaPostoperatoria,
    string? DocumentoNotaAnestesica,
    List<string> DocumentosIncidencias);
