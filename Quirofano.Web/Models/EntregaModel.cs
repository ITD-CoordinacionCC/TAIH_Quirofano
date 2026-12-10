namespace Quirofano.Web.Models;

/// <summary>Entrega de una cirugía a Piso (QX-13): circulantes que pueden entregar y la entrega, si ya se hizo.</summary>
public sealed record EntregaCirugiaModel(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoModel> Circulantes, EntregaModel? Entrega);

/// <summary>Entrega registrada (QX-13.1).</summary>
public sealed record EntregaModel(
    string FolioCirugia,
    string FolioIngreso,
    string? FolioReserva,
    string TipoAnestesia,
    string IndicacionesPostoperatorias,
    Guid EntregadoPorUuid,
    DateTime HoraSalidaSala,
    string Responsable);
