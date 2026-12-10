namespace Quirofano.Api.Domain.Constantes;

/// <summary>Estados de cirugía que usan el acceso a la sala (QX-01.6) y la programación (QX-03).</summary>
public static class EstadosCirugia
{
    public const string Programada = "PROGRAMADA";
    public const string EnPreparacion = "EN_PREPARACION";
    public const string EnCurso = "EN_CURSO";
    public const string Terminada = "TERMINADA";
    public const string Suspendida = "SUSPENDIDA";
    public const string Cancelada = "CANCELADA";

    /// <summary>La cirugía "se hace en la sala" mientras se prepara o está en curso.</summary>
    public static readonly List<string> ConAccesoASala = [EnPreparacion, EnCurso];

    public static readonly List<string> Todos = [Programada, EnPreparacion, EnCurso, Terminada, Suspendida, Cancelada];

    public const string PrefijoFolio = "QX";
}
