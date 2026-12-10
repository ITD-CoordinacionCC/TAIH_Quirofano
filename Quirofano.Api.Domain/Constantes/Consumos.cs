namespace Quirofano.Api.Domain.Constantes;

/// <summary>Consumos de la cirugía (QX-10, ENV-009 y ENV-012).</summary>
public static class Consumos
{
    public const string Material = "MATERIAL";
    public const string Medicamento = "MEDICAMENTO";
    public const string Sangre = "SANGRE";

    public static readonly List<string> Tipos = [Material, Medicamento, Sangre];

    /// <summary>Se registran durante la cirugía o al terminarla, para documentarla.</summary>
    public static readonly List<string> EstadosQuePermitenRegistrar = [EstadosCirugia.EnCurso, EstadosCirugia.Terminada];

    public const int CantidadMaxima = 999;
    public const int ClaveArticuloMaxima = 30;
    public const int DescripcionMaxima = 100;
    public const int FolioEntregaMaximo = 40;

    /// <summary>ENV-009 acordado: la unidad usada en la cirugía se transfundió.</summary>
    public const string DestinoTransfundida = "TRANSFUNDIDA";
}
