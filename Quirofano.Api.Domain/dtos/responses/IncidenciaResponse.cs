namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>La incidencia registrada, con el folio del documento en Expediente (QX-14.1).</summary>
public sealed record IncidenciaResponse(
    Guid Clave,
    string FolioCirugia,
    string Tipo,
    string Descripcion,
    DateTime FechaHora,
    Guid AutorUuid,
    string FolioDocumento,
    string Responsable,
    DateTime RegistradaEn);
