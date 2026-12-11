namespace Quirofano.Web.Models;

/// <summary>Solicitud de cirugía como la entrega la API interna (QX-02.5), con la prioridad del árbol de decisión (QX-21.1).</summary>
public sealed record SolicitudModel(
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
    List<SangreEstabilizacionModel> SangreEstabilizacion,
    int Prioridad,
    string CriterioPrioridad);

/// <summary>Sangre que el módulo de origen pidió a Banco de Sangre (REC-005).</summary>
public sealed record SangreEstabilizacionModel(
    string FolioBancoSangre, string Componente, int Solicitadas, int Entregadas, int Pendientes);
