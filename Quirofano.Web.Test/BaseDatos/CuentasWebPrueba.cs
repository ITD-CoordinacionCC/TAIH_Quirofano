namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Usuarios de prueba de la Web, como los tendría Seguridad.</summary>
public static class CuentasWebPrueba
{
    public const string BaseDatos = "quirofano_pruebas_web";
    public const string Jefe = "prueba-web-jefe";
    public const string Cirujano = "prueba-web-cirujano";
    public const string Limpieza = "prueba-web-limpieza";
    public const string Circulante = "prueba-web-circulante";
    public const string Anestesia = "prueba-web-anestesia";
    public const string Nota = "prueba-web-nota";
    public const string ProgramacionJefe = "prueba-web-programacion-jefe";
    public const string Sangre = "prueba-web-sangre";
    public const string Imagen = "prueba-web-imagen";
    public const string Consumos = "prueba-web-consumos";
    public const string Servicio = "prueba-web-servicio";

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
}
