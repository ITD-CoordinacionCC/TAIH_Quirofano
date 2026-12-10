namespace Quirofano.Api.Domain.POCOS;

public sealed class OpcionesHospital
{
    public const string Seccion = "Hospital";

    /// <summary>Zona IANA de la hora local que se intercambia con los módulos (equipo.md, "Fechas").</summary>
    public string ZonaHoraria { get; init; } = string.Empty;
}
