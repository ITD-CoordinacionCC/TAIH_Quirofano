namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/solicitudes-cirugia/{folioSolicitud}/rechazo (QX-02.5).</summary>
public sealed record RechazarSolicitudRequest(string? Motivo);
