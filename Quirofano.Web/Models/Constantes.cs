namespace Quirofano.Web.Models;

public static class Constantes
{
    public const string RutaSalud = "/salud";
    public const string RutaSalas = "api/interna/salas";
    public const string PaginaSalas = "/Salas/Index";
    public const string PaginaError = "/Error";
    public const string TipoSala = "sala";
    public const string RutaSolicitudes = "api/interna/solicitudes-cirugia";
    public const string TipoSolicitud = "solicitudCirugia";
    public const string TipoCirugia = "cirugia";
    public const string RolJefe = "QX_JEFE";
    public const string RolCirujano = "QX_CIRUJANO";
    public const string RolAnestesiologo = "QX_ANESTESIOLOGO";
    public const string RolEnfermeria = "QX_ENFERMERIA";
    public const string RutaCirugias = "api/interna/cirugias";
    public const string RutaPrograma = "api/interna/programa";
    public const string RutaBitacora = "api/interna/bitacora";
    public const string RutaRequisiciones = "api/interna/requisiciones";
    public const string TipoFaseCirugiaSegura = "faseCirugiaSegura";
    public const string TipoConteoQuirurgico = "conteoQuirurgico";
    public const string TipoIntegranteEquipo = "integranteEquipo";
    public const string TipoEncargadoVerificacion = "encargadoVerificacion";
    public const string TipoVerificacionPreoperatoria = "verificacionPreoperatoria";
    public const string EstadoProgramada = "PROGRAMADA";
    public const string EstadoTerminada = "TERMINADA";
    public const string EstadoEnPreparacion = "EN_PREPARACION";
    public const string EstadoEnCurso = "EN_CURSO";
    public const string ResultadoApta = "APTA";

    /// <summary>Lo que el equipo debe tener antes de la verificación (QX-05).</summary>
    public static readonly List<string> RolesEquipoNecesarios = ["CIRUJANO", "ANESTESIOLOGO", "CIRCULANTE"];

    /// <summary>Con estos estados se piden medicamentos; programada, solo con la verificación apta.</summary>
    public static readonly List<string> EstadosDeMedicamentos = ["EN_PREPARACION", "EN_CURSO"];

    public static readonly List<string> EstadosDetenidos = ["SUSPENDIDA", "CANCELADA"];

    public static readonly Dictionary<string, string> ColoresEstado = new()
    {
        ["PROGRAMADA"] = "primary",
        ["EN_PREPARACION"] = "info",
        ["EN_CURSO"] = "warning",
        ["TERMINADA"] = "success",
        ["SUSPENDIDA"] = "secondary",
        ["CANCELADA"] = "danger",
    };
    public const string TipoEntregaRecuperacion = "entregaRecuperacion";
    public const string TipoRegistroAnestesico = "registroAnestesico";
    public const string TipoNotaPostoperatoria = "notaPostoperatoria";
    public const string TipoProgramacionCirugia = "programacionCirugia";
    public const string TipoPedidoSangre = "pedidoSangre";
    public const string TipoEstudioImagen = "estudioImagen";
    public const string TipoConsumo = "consumo";
    public const string TipoAccionBitacora = "accionBitacora";
    public const string TipoRequisicion = "requisicion";
    public const string TipoIncidencia = "incidencia";

    /// <summary>Tipos de incidencia (QX-14); la API los vuelve a validar.</summary>
    public static readonly List<string> TiposIncidencia =
        ["EVENTO_ADVERSO", "EVENTO_CENTINELA", "CUASIFALLA", "FALLA_EQUIPO", "SUSPENSION", "OTRA"];
    public const string TipoDespachoFarmacia = "despachoFarmacia";

    /// <summary>Renglones del formulario de medicamentos (QX-22); los vacíos no se mandan.</summary>
    public const int RenglonesMedicamentos = 5;

    /// <summary>Renglones de artículos del formulario de reposición (QX-18); los vacíos no se mandan.</summary>
    public const int RenglonesReposicion = 5;

    /// <summary>Acciones de la bitácora (QX-15); la API las vuelve a validar.</summary>
    public static readonly List<string> AccionesBitacora =
        ["LIMPIEZA_RUTINA", "LIMPIEZA_A_FONDO", "FIN_LIMPIEZA", "ESTERILIZACION", "MANTENIMIENTO_EQUIPO", "FALLA_EQUIPO", "FIN_MANTENIMIENTO"];

    /// <summary>Estados para filtrar el programa del día (QX-19); la API los vuelve a validar.</summary>
    public static readonly List<string> EstadosCirugia = ["PROGRAMADA", "EN_PREPARACION", "EN_CURSO", "TERMINADA", "SUSPENDIDA", "CANCELADA"];

    /// <summary>Tipos de consumo de la cirugía (QX-10); la API los vuelve a validar.</summary>
    public static readonly List<string> TiposConsumo = ["MATERIAL", "MEDICAMENTO", "SANGRE"];

    /// <summary>Los consumos se registran con la cirugía en curso o terminada (QX-10); la API lo vuelve a validar.</summary>
    public static readonly List<string> EstadosConsumo = ["EN_CURSO", "TERMINADA"];

    /// <summary>Estudios que se piden a Imagenología durante la cirugía (QX-12); la API los vuelve a validar.</summary>
    public static readonly List<string> EstudiosImagen = ["FLUOROSCOPIA", "RADIOGRAFIA_PORTATIL"];

    /// <summary>"Durante la cirugía": se prepara o está en curso. Se pide sangre (QX-11) o imagen (QX-12); la API lo vuelve a validar.</summary>
    public static readonly List<string> EstadosDuranteCirugia = ["EN_CURSO"];

    /// <summary>Catálogo de componentes de Banco de Sangre; la API lo vuelve a validar.</summary>
    public static readonly List<string> ComponentesSangre = ["ERITROCITOS", "PLASMA_FRESCO_CONGELADO", "PLAQUETAS", "CRIOPRECIPITADO"];

    /// <summary>Catálogo de motivos para reprogramar, suspender o cancelar (QX-04.4); la API lo vuelve a validar.</summary>
    /// <summary>Cómo se lee el código de motivo que da la ficha (QX-19).</summary>
    public static readonly Dictionary<string, string> TextosMotivo = new()
    {
        ["PACIENTE_NO_APTO"] = "Paciente no apto",
        ["PACIENTE_NO_SE_PRESENTO"] = "El paciente no se presentó",
        ["SOLICITUD_DEL_PACIENTE"] = "Solicitud del paciente",
        ["DECISION_MEDICA"] = "Decisión médica",
        ["FALTA_DE_SANGRE"] = "Falta de sangre",
        ["FALTA_DE_INSUMOS"] = "Falta de insumos",
        ["FALTA_DE_PERSONAL"] = "Falta de personal",
        ["SALA_NO_DISPONIBLE"] = "Sala no disponible",
        ["EMERGENCIA"] = "Emergencia",
        ["VERIFICACION_NO_APTA"] = "Verificación preoperatoria no apta",
    };

    public static readonly List<string> MotivosMovimiento =
    [
        "PACIENTE_NO_APTO", "PACIENTE_NO_SE_PRESENTO", "SOLICITUD_DEL_PACIENTE", "DECISION_MEDICA", "FALTA_DE_SANGRE",
        "FALTA_DE_INSUMOS", "FALTA_DE_PERSONAL", "SALA_NO_DISPONIBLE", "EMERGENCIA",
    ];

    /// <summary>Estados en los que la API permite cada cambio (QX-04).</summary>
    public static readonly List<string> EstadosReprogramar = ["PROGRAMADA"];
    public static readonly List<string> EstadosSuspender = ["PROGRAMADA", "EN_PREPARACION"];
    public static readonly List<string> EstadosCancelar = ["PROGRAMADA", "EN_PREPARACION", "SUSPENDIDA"];

    /// <summary>Estados en los que se registra la anestesia (QX-08); la API los vuelve a validar.</summary>
    public static readonly List<string> EstadosAnestesia = ["EN_PREPARACION", "EN_CURSO", "TERMINADA"];

    public static readonly List<int> ClasificacionesAsa = [1, 2, 3, 4, 5, 6];

    /// <summary>Tipos de anestesia que se informan a Piso (QX-13.1); la API los vuelve a validar.</summary>
    public static readonly List<string> TiposAnestesia = ["GENERAL", "REGIONAL", "LOCAL", "SEDACION"];

    /// <summary>Roles del equipo quirúrgico (QX-05.1); la API los vuelve a validar.</summary>
    public static readonly List<string> RolesEquipo =
        ["CIRUJANO", "AYUDANTE", "ANESTESIOLOGO", "INSTRUMENTISTA", "CIRCULANTE", "RESIDENTE", "PERFUSIONISTA"];
    public const string ServicioNoDisponible = "No se pudo completar la operación en este momento. Intenta más tarde.";
    public const string PaginaSesion = "/Sesion";
    public const string PaginaInicio = "/Index";
    public const string RutaInicio = "/";
    public const string CookieSesion = "qx_sesion";
    public const string CookieAntifalsificacion = "qx_antifalsificacion";
    public const string NombreTokenApi = "access_token";
    public const string ClaimUsuario = "sub";
    public const string ClaimNombre = "preferred_username";
    public const string ClaimPersonal = "personalUuid";
    public const string ClaimRol = "rol";
    public const string PrefijoRolPersonal = "QX_";
}
