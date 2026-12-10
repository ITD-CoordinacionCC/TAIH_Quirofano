namespace Quirofano.Api.Domain.POCOS;

/// <summary>
/// Lo que respondió otro módulo: Respondio es false si no respondió, falló o respondió 429
/// (ServicioExterno). Valor puede ser null aun respondiendo, por ejemplo sin cama reservada.
/// </summary>
public sealed record RespuestaModulo<T>(bool Respondio, T? Valor)
{
    public static RespuestaModulo<T> Exito(T? valor) => new(true, valor);

    public static RespuestaModulo<T> SinRespuesta() => new(false, default);
}
