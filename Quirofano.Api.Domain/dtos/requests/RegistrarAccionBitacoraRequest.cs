namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>
/// Atributos de POST api/interna/bitacora (QX-15.1). Según el tipo: las limpiezas llevan
/// claveSala; la esterilización, la claveArticulo del instrumental; las acciones de equipo, la
/// claveArticulo del equipo y su numeroInventario. Las observaciones son opcionales.
/// </summary>
public sealed record RegistrarAccionBitacoraRequest(
    string? Tipo, string? ClaveSala, string? ClaveArticulo, string? NumeroInventario, string? Observaciones);
