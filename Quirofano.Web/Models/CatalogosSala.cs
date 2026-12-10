namespace Quirofano.Web.Models;

/// <summary>Tipos y estados de sala para las listas de la página (los mismos que valida la API).</summary>
public static class CatalogosSala
{
    public static readonly List<string> Tipos = ["GENERAL", "TRAUMATOLOGIA_ORTOPEDIA", "GINECOOBSTETRICIA", "URGENCIAS"];

    public static readonly List<string> Estados = ["DISPONIBLE", "EN_USO", "EN_LIMPIEZA", "EN_MANTENIMIENTO", "FUERA_DE_SERVICIO"];

    /// <summary>Roles que pueden registrar salas y cambiar su estado; la API lo vuelve a revisar.</summary>
    public static readonly List<string> RolesAdministradores = ["QX_JEFE", "QX_CIRUJANO", "QX_ANESTESIOLOGO"];
}
