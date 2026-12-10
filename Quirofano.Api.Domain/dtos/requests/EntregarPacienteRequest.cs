namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/entrega (QX-13.1).</summary>
public sealed record EntregarPacienteRequest(string? TipoAnestesia, string? IndicacionesPostoperatorias, Guid? EntregadoPorUuid);
