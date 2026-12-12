namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cuentas de prueba de la Web, con secretos falsos que solo existen en su base de pruebas.</summary>
public static class CuentasWebPrueba
{
    public const string BaseDatos = "quirofano_pruebas_web";
    public const string Jefe = "prueba-web-jefe";
    public const string SecretoJefe = "secreto-de-prueba-web-jefe";
    public const string Cirujano = "prueba-web-cirujano";
    public const string SecretoCirujano = "secreto-de-prueba-web-cirujano";
    public const string Limpieza = "prueba-web-limpieza";
    public const string SecretoLimpieza = "secreto-de-prueba-web-limpieza";
    public const string Circulante = "prueba-web-circulante";
    public const string SecretoCirculante = "secreto-de-prueba-web-circulante";
    public const string Anestesia = "prueba-web-anestesia";
    public const string SecretoAnestesia = "secreto-de-prueba-web-anestesia";
    public const string Nota = "prueba-web-nota";
    public const string SecretoNota = "secreto-de-prueba-web-nota";
    public const string ProgramacionJefe = "prueba-web-programacion-jefe";
    public const string SecretoProgramacionJefe = "secreto-de-prueba-web-programacion-jefe";
    public const string Sangre = "prueba-web-sangre";
    public const string SecretoSangre = "secreto-de-prueba-web-sangre";
    public const string Imagen = "prueba-web-imagen";
    public const string SecretoImagen = "secreto-de-prueba-web-imagen";
    public const string Consumos = "prueba-web-consumos";
    public const string SecretoConsumos = "secreto-de-prueba-web-consumos";
    public const string Servicio = "prueba-web-servicio";
    public const string SecretoServicio = "secreto-de-prueba-web-servicio";

    /// <summary>El rol y el módulo de cada usuario en Seguridad.</summary>
    public static readonly Dictionary<string, (string Rol, string Modulo)> Roles = new()
    {
        [Jefe] = ("QX_JEFE", "QX"),
        [Cirujano] = ("QX_CIRUJANO", "QX"),
        [Limpieza] = ("QX_LIMPIEZA", "QX"),
        [Circulante] = ("QX_ENFERMERIA", "QX"),
        [Anestesia] = ("QX_ANESTESIOLOGO", "QX"),
        [Nota] = ("QX_CIRUJANO", "QX"),
        [ProgramacionJefe] = ("QX_JEFE", "QX"),
        [Sangre] = ("QX_ANESTESIOLOGO", "QX"),
        [Imagen] = ("QX_CIRUJANO", "QX"),
        [Consumos] = ("QX_ENFERMERIA", "QX"),
        [Servicio] = ("SERVICIO", "CE"),
    };

    public const string Sql = $"""
        INSERT INTO cuentas (client_id, secret_hash, rol, modulo) VALUES
            ('{Jefe}', crypt('{SecretoJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL),
            ('{Cirujano}', crypt('{SecretoCirujano}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL),
            ('{Limpieza}', crypt('{SecretoLimpieza}', gen_salt('bf', 4)), 'QX_LIMPIEZA', NULL),
            ('{Circulante}', crypt('{SecretoCirculante}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL),
            ('{Anestesia}', crypt('{SecretoAnestesia}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL),
            ('{Nota}', crypt('{SecretoNota}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL),
            ('{ProgramacionJefe}', crypt('{SecretoProgramacionJefe}', gen_salt('bf', 4)), 'QX_JEFE', NULL),
            ('{Sangre}', crypt('{SecretoSangre}', gen_salt('bf', 4)), 'QX_ANESTESIOLOGO', NULL),
            ('{Imagen}', crypt('{SecretoImagen}', gen_salt('bf', 4)), 'QX_CIRUJANO', NULL),
            ('{Consumos}', crypt('{SecretoConsumos}', gen_salt('bf', 4)), 'QX_ENFERMERIA', NULL),
            ('{Servicio}', crypt('{SecretoServicio}', gen_salt('bf', 4)), 'SERVICIO', 'CE');
        """;
}
