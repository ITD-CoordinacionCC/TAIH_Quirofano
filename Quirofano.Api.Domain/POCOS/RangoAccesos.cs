namespace Quirofano.Api.Domain.POCOS;

/// <summary>El periodo de la consulta de la bitácora de accesos, con los dos extremos incluidos (REC-003).</summary>
public sealed record RangoAccesos(DateTime Desde, DateTime Hasta);
