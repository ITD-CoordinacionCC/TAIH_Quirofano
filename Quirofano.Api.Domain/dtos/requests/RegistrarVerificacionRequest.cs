namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/verificacion (QX-06.5 a QX-06.9).</summary>
public sealed record RegistrarVerificacionRequest(List<RespuestaPuntoRequest>? Respuestas);

/// <summary>Un punto contestado: cumplido true o false; null es sin contestar.</summary>
public sealed record RespuestaPuntoRequest(string? Punto, bool? Cumplido);
