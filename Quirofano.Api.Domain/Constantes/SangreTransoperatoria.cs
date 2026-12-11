namespace Quirofano.Api.Domain.Constantes;

/// <summary>Pedido urgente de sangre durante la cirugía (QX-11, ENV-008).</summary>
public static class SangreTransoperatoria
{
    /// <summary>"Durante la cirugía": solo mientras está en curso (QX-C.4).</summary>
    public static readonly List<string> EstadosQuePermitenPedir = [EstadosCirugia.EnCurso];

    public const string Prioridad = "URGENTE";
}
