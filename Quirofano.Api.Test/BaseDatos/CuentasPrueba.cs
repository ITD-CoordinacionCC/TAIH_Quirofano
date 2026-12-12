namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Usuarios de prueba, uno por escenario, como los tendría Seguridad.</summary>
public static class CuentasPrueba
{
    public const string BaseDatos = "quirofano_pruebas";
    public const string Cirujano = "prueba-token-cirujano";
    public const string Farmacia = "prueba-token-farmacia";
    public const string PisoHos = "prueba-token-piso-hos";
    public const string SalasJefe = "prueba-salas-jefe";
    public const string SalasLimpieza = "prueba-salas-limpieza";
    public const string SalasEnfermeria = "prueba-salas-enfermeria";
    public const string VerificacionEnfermeria = "prueba-verificacion-enfermeria";
    public const string VerificacionAnestesia = "prueba-verificacion-anestesia";
    public const string Anestesia = "prueba-anestesia";
    public const string Nota = "prueba-nota-postoperatoria";
    public const string ProgramacionJefe = "prueba-programacion-jefe";
    public const string Sangre = "prueba-sangre-anestesia";
    public const string Imagen = "prueba-imagen-cirujano";
    public const string Consumos = "prueba-consumos-circulante";
    public const string BitacoraJefe = "prueba-bitacora-jefe";
    public const string BitacoraLimpieza = "prueba-bitacora-limpieza";
    public const string BitacoraEnfermeria = "prueba-bitacora-enfermeria";
    public const string BitacoraApoyoLimpieza = "prueba-bitacora-apoyo-limpieza";
    public const string BitacoraLimpiezaApoyo = "prueba-bitacora-limpieza-apoyo";
    public const string BitacoraEnfermeriaLimpieza = "prueba-bitacora-enfermeria-limpieza";
    public const string BitacoraApoyoCirujano = "prueba-bitacora-apoyo-cirujano";
    public const string RequisicionJefe = "prueba-requisicion-jefe";
    public const string Medicamentos = "prueba-medicamentos";
    public const string Apoyo = "prueba-apoyo";
    public const string ServicioAlm = "prueba-servicio-alm";
    public const string ServicioTs = "prueba-servicio-ts";
    public const string EquipoJefe = "prueba-equipo-jefe";
    public const string Circulante = "prueba-circulante";
    public const string ServicioCe = "prueba-servicio-ce";
    public const string ServicioUrg = "prueba-servicio-urg";
    public const string ServicioPh = "prueba-servicio-ph";
    public const string ServicioSeg = "prueba-servicio-seg";

    /// <summary>El rol y el módulo de cada usuario en Seguridad.</summary>
    public static readonly Dictionary<string, (string Rol, string Modulo)> Roles = new()
    {
        [Cirujano] = ("QX_CIRUJANO", "QX"),
        [Farmacia] = ("SERVICIO", "FAR"),
        [PisoHos] = ("SERVICIO", "HOS"),
        [SalasJefe] = ("QX_JEFE", "QX"),
        [SalasLimpieza] = ("QX_LIMPIEZA", "QX"),
        [SalasEnfermeria] = ("QX_ENFERMERIA", "QX"),
        [VerificacionEnfermeria] = ("QX_ENFERMERIA", "QX"),
        [VerificacionAnestesia] = ("QX_ANESTESIOLOGO", "QX"),
        [Anestesia] = ("QX_ANESTESIOLOGO", "QX"),
        [Nota] = ("QX_CIRUJANO", "QX"),
        [ProgramacionJefe] = ("QX_JEFE", "QX"),
        [Sangre] = ("QX_ANESTESIOLOGO", "QX"),
        [Imagen] = ("QX_CIRUJANO", "QX"),
        [Consumos] = ("QX_ENFERMERIA", "QX"),
        [BitacoraJefe] = ("QX_JEFE", "QX"),
        [BitacoraLimpieza] = ("QX_LIMPIEZA", "QX"),
        [BitacoraEnfermeria] = ("QX_ENFERMERIA", "QX"),
        [BitacoraApoyoLimpieza] = ("QX_APOYO,QX_LIMPIEZA", "QX"),
        [BitacoraLimpiezaApoyo] = ("QX_LIMPIEZA,QX_APOYO", "QX"),
        [BitacoraEnfermeriaLimpieza] = ("QX_ENFERMERIA,QX_LIMPIEZA", "QX"),
        [BitacoraApoyoCirujano] = ("QX_APOYO,QX_CIRUJANO", "QX"),
        [RequisicionJefe] = ("QX_JEFE", "QX"),
        [Medicamentos] = ("QX_ANESTESIOLOGO", "QX"),
        [Apoyo] = ("QX_APOYO", "QX"),
        [ServicioAlm] = ("SERVICIO", "ALM"),
        [ServicioTs] = ("SERVICIO", "TS"),
        [EquipoJefe] = ("QX_JEFE", "QX"),
        [Circulante] = ("QX_ENFERMERIA", "QX"),
        [ServicioCe] = ("SERVICIO", "CE"),
        [ServicioUrg] = ("SERVICIO", "URG"),
        [ServicioPh] = ("SERVICIO", "PH"),
        [ServicioSeg] = ("SERVICIO", "SEG"),
    };
}
