namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía con lo que la cirugía segura necesita para decidir (QX-07).</summary>
public sealed class CirugiaEnQuirofano
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;
}
