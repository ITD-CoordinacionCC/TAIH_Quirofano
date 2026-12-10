using System.Text.Json.Serialization;

namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Respuesta de POST api/externa/v1/solicitudes-cirugia (REC-001).</summary>
public sealed record SolicitudRecibidaResponse(
    string FolioSolicitud, string Estado, DateTime FechaSolicitud, List<AvisoSolicitudResponse> Avisos)
{
    /// <summary>false en un reenvío con el mismo claveOrigen (REC-005): se responde 200 y no 201.</summary>
    [JsonIgnore]
    public bool EsNueva { get; init; } = true;
}

/// <summary>QX-02.2: otra solicitud activa del mismo paciente con la que se empalma la nueva.</summary>
public sealed record AvisoSolicitudResponse(string FolioSolicitud, string Estado, string Detalle);
