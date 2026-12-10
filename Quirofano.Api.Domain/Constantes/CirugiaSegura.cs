namespace Quirofano.Api.Domain.Constantes;

/// <summary>Fases y puntos de la lista de verificación de cirugía segura de la OMS (QX-07).</summary>
public static class CirugiaSegura
{
    public const string Entrada = "ENTRADA";
    public const string PausaQuirurgica = "PAUSA_QUIRURGICA";
    public const string Salida = "SALIDA";

    /// <summary>Las fases en el orden en que se registran (QX-07.1).</summary>
    public static readonly List<string> Fases = [Entrada, PausaQuirurgica, Salida];

    /// <summary>Puntos que se confirman en cada fase; una fase solo se registra con todos.</summary>
    public static readonly Dictionary<string, List<string>> Puntos = new()
    {
        [Entrada] =
        [
            "IDENTIDAD_CONFIRMADA", "SITIO_MARCADO", "CONSENTIMIENTO_CONFIRMADO", "EQUIPO_ANESTESIA_VERIFICADO",
            "PULSIOXIMETRO_FUNCIONANDO", "ALERGIAS_REVISADAS", "VIA_AEREA_EVALUADA", "RIESGO_HEMORRAGIA_EVALUADO",
        ],
        [PausaQuirurgica] =
        [
            "EQUIPO_PRESENTADO", "PACIENTE_SITIO_PROCEDIMIENTO_CONFIRMADOS", "PROFILAXIS_ANTIBIOTICA_REVISADA",
            "EVENTOS_CRITICOS_REVISADOS", "IMAGENES_REVISADAS",
        ],
        [Salida] =
        [
            "PROCEDIMIENTO_REGISTRADO", "CUENTA_GASAS_INSTRUMENTAL_CONFIRMADA", "MUESTRAS_ETIQUETADAS",
            "PROBLEMAS_EQUIPO_REVISADOS", "RECUPERACION_REVISADA",
        ],
    };

    /// <summary>
    /// Estado que debe tener la cirugía para registrar cada fase: la entrada y la pausa, en
    /// preparación (después de la verificación preoperatoria); la salida, en curso.
    /// </summary>
    public static readonly Dictionary<string, string> EstadoPermitido = new()
    {
        [Entrada] = EstadosCirugia.EnPreparacion,
        [PausaQuirurgica] = EstadosCirugia.EnPreparacion,
        [Salida] = EstadosCirugia.EnCurso,
    };

    public const int CantidadMaxima = 1000;
}
