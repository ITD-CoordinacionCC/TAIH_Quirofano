namespace Quirofano.Api.Domain.POCOS;

/// <summary>Resultado de buscar la cirugía en curso de una sala con una persona en su equipo.</summary>
public sealed class AccesoSala
{
    public string ClaveSala { get; init; } = string.Empty;

    /// <summary>null si la persona no está asignada a una cirugía que se hace en la sala.</summary>
    public string? FolioCirugia { get; init; }
}
