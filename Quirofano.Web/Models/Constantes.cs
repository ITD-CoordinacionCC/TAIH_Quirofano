namespace Quirofano.Web.Models;

public static class Constantes
{
    public const string RutaSalud = "/salud";
    public const string RutaToken = "api/auth/token";
    public const string RutaSalas = "api/interna/salas";
    public const string PaginaSalas = "/Salas/Index";
    public const string PaginaError = "/Error";
    public const string TipoSala = "sala";
    public const string RutaSolicitudes = "api/interna/solicitudes-cirugia";
    public const string TipoSolicitud = "solicitudCirugia";
    public const string TipoCirugia = "cirugia";
    public const string RolCirujano = "QX_CIRUJANO";
    public const string RutaCirugias = "api/interna/cirugias";
    public const string TipoFaseCirugiaSegura = "faseCirugiaSegura";
    public const string TipoConteoQuirurgico = "conteoQuirurgico";
    public const string TipoIntegranteEquipo = "integranteEquipo";
    public const string TipoEncargadoVerificacion = "encargadoVerificacion";
    public const string TipoVerificacionPreoperatoria = "verificacionPreoperatoria";
    public const string EstadoProgramada = "PROGRAMADA";
    public const string EstadoTerminada = "TERMINADA";
    public const string TipoEntregaRecuperacion = "entregaRecuperacion";
    public const string TipoRegistroAnestesico = "registroAnestesico";
    public const string TipoNotaPostoperatoria = "notaPostoperatoria";

    /// <summary>Estados en los que se registra la anestesia (QX-08); la API los vuelve a validar.</summary>
    public static readonly List<string> EstadosAnestesia = ["EN_PREPARACION", "EN_CURSO", "TERMINADA"];

    public static readonly List<int> ClasificacionesAsa = [1, 2, 3, 4, 5, 6];

    /// <summary>Tipos de anestesia que se informan a Piso (QX-13.1); la API los vuelve a validar.</summary>
    public static readonly List<string> TiposAnestesia = ["GENERAL", "REGIONAL", "LOCAL", "SEDACION"];

    /// <summary>Roles del equipo quirúrgico (QX-05.1); la API los vuelve a validar.</summary>
    public static readonly List<string> RolesEquipo =
        ["CIRUJANO", "AYUDANTE", "ANESTESIOLOGO", "INSTRUMENTISTA", "CIRCULANTE", "RESIDENTE", "PERFUSIONISTA"];
    public const string ServicioNoDisponible = "No se pudo completar la operación en este momento. Intenta más tarde.";
    public const string PaginaLogin = "/Login";
    public const string PaginaInicio = "/Index";
    public const string RutaInicio = "/";
    public const string CookieSesion = "qx_sesion";
    public const string CookieAntifalsificacion = "qx_antifalsificacion";
    public const string NombreTokenApi = "access_token";
    public const string ClaimUsuario = "sub";
    public const string ClaimRol = "rol";
    public const string PrefijoRolPersonal = "QX_";
}
