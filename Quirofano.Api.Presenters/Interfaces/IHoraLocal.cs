namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Hora local del hospital, sin zona y al segundo, como se intercambia con los módulos.</summary>
public interface IHoraLocal
{
    DateTime Ahora();

    /// <summary>La misma hora en UTC (Kind Utc), al segundo, para los contratos que la piden con "Z" (ENV-009).</summary>
    DateTime AhoraUtc();
}
