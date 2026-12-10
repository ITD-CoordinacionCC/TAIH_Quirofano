namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// La entrega de una cirugía: su estado, las circulantes del equipo que pueden entregar y, si ya se
/// entregó, la entrega (null si no).
/// </summary>
public sealed record EntregaCirugiaResponse(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoResponse> Circulantes, EntregaResponse? Entrega);

/// <summary>Entrega registrada (QX-13.1): folioIngreso es el que dio Piso.</summary>
public sealed record EntregaResponse(
    string FolioCirugia,
    string FolioIngreso,
    string? FolioReserva,
    string TipoAnestesia,
    string IndicacionesPostoperatorias,
    Guid EntregadoPorUuid,
    DateTime HoraSalidaSala,
    string Responsable);
