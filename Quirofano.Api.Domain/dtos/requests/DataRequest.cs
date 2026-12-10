namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Formato de los cuerpos de petición: { "data": { "type", "attributes" } }.</summary>
public sealed record DataRequest<T>(DatosRequest<T> Data);

public sealed record DatosRequest<T>(string Type, T Attributes);
