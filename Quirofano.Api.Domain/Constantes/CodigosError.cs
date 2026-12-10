namespace Quirofano.Api.Domain.Constantes;

/// <summary>Valores de "code" en las respuestas de error: claves descriptivas en MAYÚSCULAS.</summary>
public static class CodigosError
{
    public const string CredencialesRequeridas = "CREDENCIALES_REQUERIDAS";
    public const string CredencialesInvalidas = "CREDENCIALES_INVALIDAS";
    public const string TokenRequerido = "TOKEN_REQUERIDO";
    public const string DemasiadasPeticiones = "DEMASIADAS_PETICIONES";
}
