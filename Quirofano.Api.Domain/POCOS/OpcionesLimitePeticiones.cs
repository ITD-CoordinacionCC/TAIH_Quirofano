namespace Quirofano.Api.Domain.POCOS;

public sealed class OpcionesLimitePeticiones
{
    public const string Seccion = "LimitePeticiones";

    public LimiteVentana General { get; init; } = new();

    public LimiteVentana Token { get; init; } = new();

    /// <summary>Tope total de POST api/auth/token por IP, sumando todas las cuentas.</summary>
    public LimiteVentana TokenPorIp { get; init; } = new();
}

public sealed class LimiteVentana
{
    public int Limite { get; init; }

    public int VentanaSegundos { get; init; }
}
