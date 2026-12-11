namespace Quirofano.Api.Domain.Constantes;

/// <summary>Pedidos de medicamentos a Farmacia (QX-22, ENV-010).</summary>
public static class DespachosFarmacia
{
    public const string PrefijoFolio = "QX-MED";
    public const string TipoDespacho = "KIT_QUIRURGICO";

    /// <summary>ENV-010 solo muestra este valor de prioridad.</summary>
    public const string Prioridad = "NORMAL";

    /// <summary>Punto de la verificación preoperatoria que confirma las alergias (QX-06).</summary>
    public const string PuntoAlergias = "ALERGIAS_REVISADAS";

    public const int MedicamentosMaximos = 50;
    public const int CantidadMaxima = 9999;

    /// <summary>Se piden antes de la cirugía o durante ella.</summary>
    public static readonly List<string> EstadosQuePermitenPedir =
        [EstadosCirugia.Programada, EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso];
}
