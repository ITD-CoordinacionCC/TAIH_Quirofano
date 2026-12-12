namespace Quirofano.Api.Domain.Constantes;

/// <summary>Resultados, estados de consulta y puntos de la verificación preoperatoria (QX-06).</summary>
public static class Verificacion
{
    public const string Apta = "APTA";
    public const string NoApta = "NO_APTA";
    public const string NoVerificado = "NO_VERIFICADO";

    /// <summary>Cómo respondió un módulo consultado.</summary>
    public const string Confirmado = "CONFIRMADO";
    public const string NoEncontrado = "NO_ENCONTRADO";
    public const string NoRequerido = "NO_REQUERIDO";

    /// <summary>Puntos que se calculan con lo que respondieron Trabajo Social y Expediente.</summary>
    public const string IdentidadConfirmada = "IDENTIDAD_CONFIRMADA";
    public const string ResumenClinicoDisponible = "RESUMEN_CLINICO_DISPONIBLE";

    /// <summary>
    /// Puntos que contesta el encargado (QX-06.9). El consentimiento lo confirma con el documento
    /// firmado, porque Trabajo Social no es su dueño (equipo.md, "Verificación preoperatoria"), y
    /// los estudios preoperatorios con el expediente, porque Expediente no los manda (ENV-001).
    /// </summary>
    public static readonly List<string> Puntos =
    [
        "CONSENTIMIENTO_QUIRURGICO_FIRMADO", "CONSENTIMIENTO_ANESTESICO_FIRMADO", "AYUNO_CUMPLIDO",
        "ALERGIAS_REVISADAS", "MEDICAMENTOS_REVISADOS", "ESTUDIOS_PREOPERATORIOS_REVISADOS", "SITIO_QUIRURGICO_MARCADO",
    ];

    /// <summary>Roles del equipo de la cirugía que pueden ser el encargado de la verificación (QX-06.1).</summary>
    public static readonly List<string> RolesEncargado =
        [RolesEquipo.Anestesiologo, RolesEquipo.Circulante, RolesEquipo.Instrumentista];

    public const string TrabajoSocial = "Trabajo Social";
    public const string Expediente = "Expediente Clínico";
    public const string BancoSangre = "Banco de Sangre";

    public const string MovimientoSuspension = MovimientosCirugia.Suspension;
}
