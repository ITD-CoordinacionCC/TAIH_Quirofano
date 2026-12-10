namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Hora local del hospital, sin zona y al segundo, como se intercambia con los módulos.</summary>
public interface IHoraLocal
{
    DateTime Ahora();
}
