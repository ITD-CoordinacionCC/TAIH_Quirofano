namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cuentas de prueba, una por escenario. Sus secretos son falsos y solo existen en la base
/// de pruebas: no abren nada real.
/// </summary>
public static class CuentasPrueba
{
    public const string BaseDatos = "quirofano_pruebas";
    public const string Cirujano = "prueba-token-cirujano";
    public const string SecretoCirujano = "secreto-de-prueba-cirujano";
    public const string Farmacia = "prueba-token-farmacia";
    public const string SecretoFarmacia = "secreto-de-prueba-farmacia";
    public const string PisoHos = "prueba-token-piso-hos";
    public const string SecretoPisoHos = "secreto-de-prueba-piso-hos";
    public const string SalasJefe = "prueba-salas-jefe";
    public const string SecretoSalasJefe = "secreto-de-prueba-salas-jefe";
    public const string SalasLimpieza = "prueba-salas-limpieza";
    public const string SecretoSalasLimpieza = "secreto-de-prueba-salas-limpieza";
    public const string SalasEnfermeria = "prueba-salas-enfermeria";
    public const string SecretoSalasEnfermeria = "secreto-de-prueba-salas-enfermeria";
    public const string VerificacionEnfermeria = "prueba-verificacion-enfermeria";
    public const string SecretoVerificacionEnfermeria = "secreto-de-prueba-verificacion-enfermeria";
    public const string VerificacionAnestesia = "prueba-verificacion-anestesia";
    public const string SecretoVerificacionAnestesia = "secreto-de-prueba-verificacion-anestesia";
    public const string Anestesia = "prueba-anestesia";
    public const string SecretoAnestesia = "secreto-de-prueba-anestesia";
    public const string Nota = "prueba-nota-postoperatoria";
    public const string SecretoNota = "secreto-de-prueba-nota-postoperatoria";
    public const string ProgramacionJefe = "prueba-programacion-jefe";
    public const string SecretoProgramacionJefe = "secreto-de-prueba-programacion-jefe";
    public const string Sangre = "prueba-sangre-anestesia";
    public const string SecretoSangre = "secreto-de-prueba-sangre-anestesia";
    public const string Imagen = "prueba-imagen-cirujano";
    public const string SecretoImagen = "secreto-de-prueba-imagen-cirujano";
    public const string Consumos = "prueba-consumos-circulante";
    public const string SecretoConsumos = "secreto-de-prueba-consumos-circulante";
    public const string BitacoraJefe = "prueba-bitacora-jefe";
    public const string SecretoBitacoraJefe = "secreto-de-prueba-bitacora-jefe";
    public const string BitacoraLimpieza = "prueba-bitacora-limpieza";
    public const string SecretoBitacoraLimpieza = "secreto-de-prueba-bitacora-limpieza";
    public const string BitacoraEnfermeria = "prueba-bitacora-enfermeria";
    public const string SecretoBitacoraEnfermeria = "secreto-de-prueba-bitacora-enfermeria";
    public const string RequisicionJefe = "prueba-requisicion-jefe";
    public const string SecretoRequisicionJefe = "secreto-de-prueba-requisicion-jefe";
    public const string Medicamentos = "prueba-medicamentos";
    public const string SecretoMedicamentos = "secreto-de-prueba-medicamentos";
    public const string Apoyo = "prueba-apoyo";
    public const string SecretoApoyo = "secreto-de-prueba-apoyo";
    public const string ServicioAlm = "prueba-servicio-alm";
    public const string SecretoServicioAlm = "secreto-de-prueba-servicio-alm";
    public const string ServicioTs = "prueba-servicio-ts";
    public const string SecretoServicioTs = "secreto-de-prueba-servicio-ts";
    public const string EquipoJefe = "prueba-equipo-jefe";
    public const string SecretoEquipoJefe = "secreto-de-prueba-equipo-jefe";
    public const string Circulante = "prueba-circulante";
    public const string SecretoCirculante = "secreto-de-prueba-circulante";
    public const string ServicioCe = "prueba-servicio-ce";
    public const string SecretoServicioCe = "secreto-de-prueba-servicio-ce";
    public const string ServicioUrg = "prueba-servicio-urg";
    public const string SecretoServicioUrg = "secreto-de-prueba-servicio-urg";
    public const string ServicioPh = "prueba-servicio-ph";
    public const string SecretoServicioPh = "secreto-de-prueba-servicio-ph";
    public const string ServicioSeg = "prueba-servicio-seg";
    public const string SecretoServicioSeg = "secreto-de-prueba-servicio-seg";
    public const string Inactiva = "prueba-token-inactiva";
    public const string SecretoInactiva = "secreto-de-prueba-inactiva";
    public const string NoExiste = "prueba-token-no-existe";
    public const string SecretoMuyLargo =
        "secreto-de-prueba-con-mas-de-setenta-y-dos-caracteres-que-es-el-limite-de-bcrypt";
    public const string ClientIdMuyLargo = "prueba-token-con-un-client-id-de-mas-de-sesenta-caracteres-x";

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
        [Inactiva] = ("QX_JEFE", "QX"),
    };

    /// <summary>Secreto de cada cuenta, para que las pruebas reciban solo el client_id.</summary>
    public static readonly Dictionary<string, string> Secretos = new()
    {
        [Cirujano] = SecretoCirujano,
        [Farmacia] = SecretoFarmacia,
        [PisoHos] = SecretoPisoHos,
        [SalasJefe] = SecretoSalasJefe,
        [SalasLimpieza] = SecretoSalasLimpieza,
        [SalasEnfermeria] = SecretoSalasEnfermeria,
        [EquipoJefe] = SecretoEquipoJefe,
        [Anestesia] = SecretoAnestesia,
        [Nota] = SecretoNota,
        [ProgramacionJefe] = SecretoProgramacionJefe,
        [Sangre] = SecretoSangre,
        [Imagen] = SecretoImagen,
        [Consumos] = SecretoConsumos,
        [BitacoraJefe] = SecretoBitacoraJefe,
        [BitacoraLimpieza] = SecretoBitacoraLimpieza,
        [BitacoraEnfermeria] = SecretoBitacoraEnfermeria,
        [RequisicionJefe] = SecretoRequisicionJefe,
        [Medicamentos] = SecretoMedicamentos,
        [Apoyo] = SecretoApoyo,
        [ServicioAlm] = SecretoServicioAlm,
        [ServicioTs] = SecretoServicioTs,
        [VerificacionEnfermeria] = SecretoVerificacionEnfermeria,
        [VerificacionAnestesia] = SecretoVerificacionAnestesia,
        [Circulante] = SecretoCirculante,
        [ServicioCe] = SecretoServicioCe,
        [ServicioUrg] = SecretoServicioUrg,
        [ServicioPh] = SecretoServicioPh,
        [ServicioSeg] = SecretoServicioSeg,
    };

    public const string Sql = $"""
        INSERT INTO cuentas (client_id, secret_hash, rol, modulo, activa) VALUES
            ('{Cirujano}', crypt('{SecretoCirujano}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL, true),
            ('{Farmacia}', crypt('{SecretoFarmacia}', gen_salt('bf', 4)), 'SERVICIO', 'FAR', true),
            ('{PisoHos}', crypt('{SecretoPisoHos}', gen_salt('bf', 4)), 'SERVICIO', 'HOS', true),
            ('{SalasJefe}', crypt('{SecretoSalasJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL, true),
            ('{SalasLimpieza}', crypt('{SecretoSalasLimpieza}', gen_salt('bf', 4)), 'QX_LIMPIEZA', NULL, true),
            ('{SalasEnfermeria}', crypt('{SecretoSalasEnfermeria}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL, true),
            ('{VerificacionEnfermeria}', crypt('{SecretoVerificacionEnfermeria}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL, true),
            ('{VerificacionAnestesia}', crypt('{SecretoVerificacionAnestesia}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL, true),
            ('{Anestesia}', crypt('{SecretoAnestesia}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL, true),
            ('{Nota}', crypt('{SecretoNota}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL, true),
            ('{ProgramacionJefe}', crypt('{SecretoProgramacionJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL, true),
            ('{Sangre}', crypt('{SecretoSangre}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL, true),
            ('{Imagen}', crypt('{SecretoImagen}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL, true),
            ('{Consumos}', crypt('{SecretoConsumos}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL, true),
            ('{BitacoraJefe}', crypt('{SecretoBitacoraJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL, true),
            ('{BitacoraLimpieza}', crypt('{SecretoBitacoraLimpieza}', gen_salt('bf', 4)), 'QX_LIMPIEZA', NULL, true),
            ('{BitacoraEnfermeria}', crypt('{SecretoBitacoraEnfermeria}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL, true),
            ('{RequisicionJefe}', crypt('{SecretoRequisicionJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL, true),
            ('{Medicamentos}', crypt('{SecretoMedicamentos}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL, true),
            ('{Apoyo}', crypt('{SecretoApoyo}', gen_salt('bf', 4)), 'QX_APOYO', NULL, true),
            ('{ServicioAlm}', crypt('{SecretoServicioAlm}', gen_salt('bf', 4)), 'SERVICIO', 'ALM', true),
            ('{ServicioTs}', crypt('{SecretoServicioTs}', gen_salt('bf', 4)), 'SERVICIO', 'TS', true),
            ('{EquipoJefe}', crypt('{SecretoEquipoJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL, true),
            ('{Circulante}', crypt('{SecretoCirculante}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL, true),
            ('{ServicioCe}', crypt('{SecretoServicioCe}', gen_salt('bf', 4)), 'SERVICIO', 'CE', true),
            ('{ServicioUrg}', crypt('{SecretoServicioUrg}', gen_salt('bf', 4)), 'SERVICIO', 'URG', true),
            ('{ServicioPh}', crypt('{SecretoServicioPh}', gen_salt('bf', 4)), 'SERVICIO', 'PH', true),
            ('{ServicioSeg}', crypt('{SecretoServicioSeg}', gen_salt('bf', 4)), 'SERVICIO', 'SEG', true),
            ('{Inactiva}', crypt('{SecretoInactiva}', gen_salt('bf', 4)), 'QX_JEFE', NULL, false);
        """;
}
