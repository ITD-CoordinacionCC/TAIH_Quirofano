namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folio}/incidencias (QX-14.1). fechaHora es cuándo ocurrió, en hora local.</summary>
public sealed record RegistrarIncidenciaRequest(string? Tipo, string? Descripcion, DateTime? FechaHora, Guid? AutorUuid);
