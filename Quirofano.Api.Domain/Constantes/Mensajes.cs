namespace Quirofano.Api.Domain.Constantes;

public static class Mensajes
{
    public const string FaltanCredenciales = "Faltan client_id o client_secret.";
    public const string CredencialesInvalidas = "Las credenciales no son válidas.";
    public const string SinToken = "La petición necesita un token válido.";
    public const string DemasiadasPeticiones = "Se superó el límite de peticiones. Intenta más tarde.";
    public const string SinPermiso = "Tu rol no tiene permiso para esta acción.";
    public const string SolicitudInvalida = "El cuerpo de la petición no tiene el formato { \"data\": { \"type\", \"attributes\" } }.";
    public const string ClaveSalaInvalida = "La clave de la sala es obligatoria y admite hasta 10 caracteres.";
    public const string NombreSalaInvalido = "El nombre de la sala es obligatorio y admite hasta 80 caracteres.";
    public const string TipoSalaInvalido =
        "El tipo de sala debe ser GENERAL, TRAUMATOLOGIA_ORTOPEDIA, GINECOOBSTETRICIA o URGENCIAS.";
    public const string EstadoSalaInvalido =
        "El estado de la sala debe ser DISPONIBLE, EN_USO, EN_LIMPIEZA, EN_MANTENIMIENTO o FUERA_DE_SERVICIO.";

    /// <summary>{0}: la clave de la sala.</summary>
    public const string SalaDuplicada = "Ya existe una sala con la clave {0}.";

    /// <summary>{0}: la clave de la sala.</summary>
    public const string SalaNoEncontrada = "La sala {0} no existe.";
}
