namespace Quirofano.Api.Domain.Constantes;

public static class Mensajes
{
    public const string FaltanCredenciales = "Faltan client_id o client_secret.";
    public const string CredencialesInvalidas = "Las credenciales no son válidas.";
    public const string SinToken = "La petición necesita un token válido.";
    public const string DemasiadasPeticiones = "Se superó el límite de peticiones. Intenta más tarde.";
}
