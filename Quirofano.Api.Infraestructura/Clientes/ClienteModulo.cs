using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>
/// Base de los clientes de otros módulos: si el módulo no responde a tiempo o la conexión falla,
/// regresa "sin respuesta" (ServicioExterno, sección 15 de CLAUDE.md).
/// </summary>
public abstract class ClienteModulo(HttpClient cliente)
{
    protected async Task<RespuestaModulo<T>> EnviarAsync<T>(
        HttpRequestMessage peticion,
        Func<HttpResponseMessage, CancellationToken, Task<RespuestaModulo<T>>> interpretar,
        CancellationToken cancelacion)
    {
        using (peticion)
        {
            try
            {
                using var respuesta = await cliente.SendAsync(peticion, cancelacion);
                return await interpretar(respuesta, cancelacion);
            }
            catch (HttpRequestException)
            {
                return RespuestaModulo<T>.SinRespuesta();
            }
            catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
            {
                return RespuestaModulo<T>.SinRespuesta();
            }
        }
    }
}
