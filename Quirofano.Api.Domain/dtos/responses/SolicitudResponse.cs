namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// Solicitud para la API interna: la lista de pendientes y el rechazo (QX-02.5). prioridad y
/// criterioPrioridad salen del árbol de decisión (QX-21.1); el nivel 1 es el más alto.
/// </summary>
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
    DateTime FechaSolicitud,
    int DuracionMinutos,
    List<SangreEstabilizacionResponse> SangreEstabilizacion,
    int Prioridad,
    string CriterioPrioridad);

/// <summary>Sangre que el módulo de origen pidió a Banco de Sangre; se muestra con la solicitud (REC-005).</summary>
public sealed record SangreEstabilizacionResponse(
    string FolioBancoSangre, string Componente, int Solicitadas, int Entregadas, int Pendientes);
