namespace Quirofano.Api.Domain.Constantes;

/// <summary>Entrega del paciente a Piso para su recuperación (QX-13, ENV-015).</summary>
public static class Entrega
{
    /// <summary>Tipos de anestesia que se informan a Piso.</summary>
    public static readonly List<string> TiposAnestesia = ["GENERAL", "REGIONAL", "LOCAL", "SEDACION"];

    public const int LargoIndicaciones = 500;
}
