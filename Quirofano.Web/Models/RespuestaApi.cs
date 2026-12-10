namespace Quirofano.Web.Models;

/// <summary>Formato de las respuestas correctas de la API: { "data": { "type", "attributes" } }.</summary>
public sealed record RespuestaApi<T>(DatosApi<T> Data);

public sealed record DatosApi<T>(string Type, T Attributes);
