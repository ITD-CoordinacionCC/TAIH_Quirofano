namespace Quirofano.Api.Domain.Constantes;

/// <summary>Estados de cirugía que usa el acceso a la sala (QX-01.6).</summary>
public static class EstadosCirugia
{
    public const string EnPreparacion = "EN_PREPARACION";
    public const string EnCurso = "EN_CURSO";

    /// <summary>La cirugía "se hace en la sala" mientras se prepara o está en curso.</summary>
    public static readonly List<string> ConAccesoASala = [EnPreparacion, EnCurso];
}
