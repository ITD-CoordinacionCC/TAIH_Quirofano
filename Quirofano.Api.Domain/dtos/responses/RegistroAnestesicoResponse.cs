namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// El registro anestésico de una cirugía: su estado, los anestesiólogos del equipo y, si ya se
/// registró, la anestesia (null si no).
/// </summary>
public sealed record AnestesiaCirugiaResponse(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoResponse> Anestesiologos, RegistroAnestesicoResponse? Anestesia);

/// <summary>Registro anestésico (QX-08.1): folioDocumento es el que dio Expediente a la nota.</summary>
public sealed record RegistroAnestesicoResponse(
    string FolioCirugia,
    string TipoAnestesia,
    int ClasificacionAsa,
    DateTime HoraInicio,
    DateTime? HoraFin,
    Guid AnestesiologoUuid,
    List<MedicamentoResponse> Medicamentos,
    List<EventoResponse> Eventos,
    string FolioDocumento,
    string Responsable,
    DateTime RegistradaEn);

public sealed record MedicamentoResponse(string Nombre, string Dosis, string Via);

public sealed record EventoResponse(DateTime Hora, string Descripcion);
