namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con su paciente y su sala, para pedir un estudio de imagen (QX-12).</summary>
public sealed class CirugiaParaEstudio
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public string ClaveSala { get; init; } = string.Empty;
}

/// <summary>ENV-016: lo que Quirófano manda a Imagenología (POST api/solicitudes).</summary>
public sealed record SolicitudEstudioImagen(
    Guid ClaveOrigen, string FolioReferencia, Guid PacienteUuid, string Estudio, Guid MedicoSolicitanteUuid, string Indicaciones);

/// <summary>ENV-017: lo que Imagenología tiene de la solicitud.</summary>
public sealed record EstadoEstudioImagen(string Estudio, string Estado, DateTime? FechaActualizacion);
