namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Una acción de la bitácora, con el estado en que dejó la sala o el equipo (QX-15).</summary>
public sealed record AccionBitacoraResponse(
    Guid Clave,
    string Tipo,
    string? ClaveSala,
    string? ClaveArticulo,
    string? NumeroInventario,
    string? Observaciones,
    string? EstadoResultante,
    string Responsable,
    DateTime RegistradaEn);

/// <summary>QX-15.6: el reporte de la bitácora de un día, por sala, equipo o tipo de acción.</summary>
public sealed record BitacoraResponse(DateOnly Fecha, string? ClaveSala, string? Equipo, string? Tipo, List<AccionBitacoraResponse> Acciones);
