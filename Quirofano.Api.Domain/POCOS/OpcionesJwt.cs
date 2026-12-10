namespace Quirofano.Api.Domain.POCOS;

public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";
    public const int LlaveLongitudMinima = 32;

    public string Emisor { get; init; } = string.Empty;

    public string Audiencia { get; init; } = string.Empty;

    public int VigenciaMinutos { get; init; }

    public string Llave { get; init; } = string.Empty;
}
