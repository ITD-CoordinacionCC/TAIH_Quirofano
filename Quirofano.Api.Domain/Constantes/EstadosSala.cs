namespace Quirofano.Api.Domain.Constantes;

/// <summary>Estados de sala (QX-01.5). Iguales al CHECK de salas.estado.</summary>
public static class EstadosSala
{
    public const string Disponible = "DISPONIBLE";
    public const string EnUso = "EN_USO";
    public const string EnLimpieza = "EN_LIMPIEZA";
    public const string EnMantenimiento = "EN_MANTENIMIENTO";
    public const string FueraDeServicio = "FUERA_DE_SERVICIO";

    public static readonly List<string> Todos = [Disponible, EnUso, EnLimpieza, EnMantenimiento, FueraDeServicio];
}
