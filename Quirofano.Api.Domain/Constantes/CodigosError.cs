namespace Quirofano.Api.Domain.Constantes;

/// <summary>Valores de "code" en las respuestas de error: claves descriptivas en MAYÚSCULAS.</summary>
public static class CodigosError
{
    public const string CredencialesRequeridas = "CREDENCIALES_REQUERIDAS";
    public const string CredencialesInvalidas = "CREDENCIALES_INVALIDAS";
    public const string TokenRequerido = "TOKEN_REQUERIDO";
    public const string DemasiadasPeticiones = "DEMASIADAS_PETICIONES";
    public const string SinPermiso = "SIN_PERMISO";
    public const string SolicitudInvalida = "SOLICITUD_INVALIDA";
    public const string ClaveSalaInvalida = "CLAVE_SALA_INVALIDA";
    public const string NombreSalaInvalido = "NOMBRE_SALA_INVALIDO";
    public const string TipoSalaInvalido = "TIPO_SALA_INVALIDO";
    public const string EstadoSalaInvalido = "ESTADO_SALA_INVALIDO";
    public const string SalaDuplicada = "SALA_DUPLICADA";
    public const string SalaNoEncontrada = "SALA_NO_ENCONTRADA";
}
