namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>GET api/externa/v1/solicitudes-cirugia/{folioSolicitud} (REC-001): así se entera el módulo de origen (QX-03.1).</summary>
public sealed record EstadoSolicitudResponse(
    string FolioSolicitud, string FolioReferencia, string Estado, string? MotivoRechazo, CirugiaSolicitudResponse? Cirugia);

/// <summary>ultimoMovimiento es la última reprogramación, suspensión o retraso; null si no hay.</summary>
public sealed record CirugiaSolicitudResponse(
    string FolioCirugia, string Estado, string ClaveSala, DateTime InicioProgramado, DateTime FinProgramado, MovimientoResponse? UltimoMovimiento);
