namespace Quirofano.Api.Presenters.Resultados;

/// <summary>Un error de negocio: su código (en MAYÚSCULAS) y su detalle en español.</summary>
public sealed record ErrorResultado(string Codigo, string Detalle);
