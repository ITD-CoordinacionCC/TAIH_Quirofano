namespace Quirofano.Api.Domain.Constantes;

/// <summary>Pedido urgente de sangre durante la cirugía (QX-11, ENV-008).</summary>
public static class SangreTransoperatoria
{
    /// <summary>"Durante la cirugía": mientras se prepara o está en curso.</summary>
    public static readonly List<string> EstadosQuePermitenPedir = [EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso];

    public const string Prioridad = "URGENTE";
}
