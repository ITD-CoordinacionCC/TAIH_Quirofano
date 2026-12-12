namespace Quirofano.Api.Domain.Constantes;

/// <summary>Reprogramar, suspender o cancelar una cirugía (QX-04).</summary>
public static class MovimientosCirugia
{
    public const string Reprogramacion = "REPROGRAMACION";
    public const string Suspension = "SUSPENSION";

    /// <summary>QX-21.2: la cirugía se recorre porque entró una emergencia en su sala.</summary>
    public const string Retraso = "RETRASO";

    /// <summary>Motivo del retraso, del mismo catálogo (QX-04.4).</summary>
    public const string MotivoRetraso = "EMERGENCIA";

    /// <summary>
    /// La ficha (QX-19) da este código por una suspensión de la verificación, cuyo motivo guardado
    /// dice qué puntos fallaron. No es del catálogo: nadie lo elige al suspender.
    /// </summary>
    public const string MotivoVerificacionNoApta = "VERIFICACION_NO_APTA";

    /// <summary>Catálogo de motivos (QX-04.4). Va igual a Banco de Sangre al liberar la sangre (ENV-007).</summary>
    public static readonly List<string> Motivos =
    [
        "PACIENTE_NO_APTO",
        "PACIENTE_NO_SE_PRESENTO",
        "SOLICITUD_DEL_PACIENTE",
        "DECISION_MEDICA",
        "FALTA_DE_SANGRE",
        "FALTA_DE_INSUMOS",
        "FALTA_DE_PERSONAL",
        "SALA_NO_DISPONIBLE",
        "EMERGENCIA",
    ];

    /// <summary>Solo una cirugía programada cambia de sala u horario (QX-04.1).</summary>
    public static readonly List<string> EstadosQuePermitenReprogramar = [EstadosCirugia.Programada];

    /// <summary>Se suspende antes de empezar (QX-04.2).</summary>
    public static readonly List<string> EstadosQuePermitenSuspender = [EstadosCirugia.Programada, EstadosCirugia.EnPreparacion];

    /// <summary>Se cancela antes de empezar, también si ya estaba suspendida (QX-04.3).</summary>
    public static readonly List<string> EstadosQuePermitenCancelar =
        [EstadosCirugia.Programada, EstadosCirugia.EnPreparacion, EstadosCirugia.Suspendida];
}
