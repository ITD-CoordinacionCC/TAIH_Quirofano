using Microsoft.Extensions.Options;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.services;

public sealed class HoraLocal(TimeProvider reloj, IOptions<OpcionesHospital> opciones) : IHoraLocal
{
    private readonly TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById(opciones.Value.ZonaHoraria);

    public DateTime AhoraUtc()
    {
        var utc = reloj.GetUtcNow().UtcDateTime;
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerSecond));
    }

    public DateTime Ahora()
    {
        var local = TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime;
        return local.AddTicks(-(local.Ticks % TimeSpan.TicksPerSecond));
    }
}
