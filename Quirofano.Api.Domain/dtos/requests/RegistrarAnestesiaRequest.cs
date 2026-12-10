namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/anestesia (QX-08.1). Las listas aceptan [] o null.</summary>
public sealed record RegistrarAnestesiaRequest(
    string? TipoAnestesia,
    int? ClasificacionAsa,
    DateTime? HoraInicio,
    DateTime? HoraFin,
    Guid? AnestesiologoUuid,
    List<MedicamentoRequest>? Medicamentos,
    List<EventoRequest>? Eventos);

public sealed record MedicamentoRequest(string? Nombre, string? Dosis, string? Via);

public sealed record EventoRequest(DateTime? Hora, string? Descripcion);
