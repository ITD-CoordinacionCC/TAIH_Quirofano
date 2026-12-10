namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Solicitud para la API interna: la lista de pendientes y el rechazo (QX-02.5).</summary>
public sealed record SolicitudResponse(
    string FolioSolicitud,
    string ModuloOrigen,
    string FolioReferencia,
    Guid PacienteUuid,
    string ClaveProcedimiento,
    string Procedimiento,
    string Diagnostico,
    string TipoCirugia,
    bool RequiereSangre,
    string? ComponenteSangre,
    int? UnidadesSangre,
    string Estado,
    string? MotivoRechazo,
    DateTime FechaSolicitud);
