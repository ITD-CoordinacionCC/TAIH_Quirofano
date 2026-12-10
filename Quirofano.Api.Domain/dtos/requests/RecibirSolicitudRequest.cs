namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/externa/v1/solicitudes-cirugia (REC-001, REC-005 y REC-008).</summary>
public sealed record RecibirSolicitudRequest(
    string? ModuloOrigen,
    string? FolioReferencia,
    Guid? ClaveOrigen,
    Guid? PacienteUuid,
    Guid? MedicoSolicitanteUuid,
    string? ClaveProcedimiento,
    string? Diagnostico,
    string? Cie10,
    string? TipoCirugia,
    int? EdadPaciente,
    bool? PacienteEmbarazada,
    bool? RequiereSangre,
    string? ComponenteSangre,
    int? UnidadesSangre,
    List<SangreEstabilizacionRequest>? SangreEstabilizacion);

public sealed record SangreEstabilizacionRequest(
    string? FolioBancoSangre, string? Componente, int? Solicitadas, int? Entregadas, int? Pendientes);
