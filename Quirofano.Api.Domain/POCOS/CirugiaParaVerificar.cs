namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con lo que la verificación preoperatoria necesita de ella y de su solicitud (QX-06).</summary>
public sealed class CirugiaParaVerificar
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public string? Encargado { get; init; }

    public Guid PacienteUuid { get; init; }

    public string? ComponenteSangre { get; init; }
}
