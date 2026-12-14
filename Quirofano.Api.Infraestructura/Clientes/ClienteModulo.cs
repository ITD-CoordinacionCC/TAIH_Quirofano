using System.Net;
using System.Text.Json;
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

    /// <summary>400, 404 o 422: el módulo rechazó los datos.</summary>
    protected static bool EsRechazo(HttpResponseMessage respuesta) =>
        respuesta.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity;

    /// <summary>
    /// El motivo de un rechazo: { observacion } o el formato de errores { errors: [ "texto" ] }.
    /// Sin ninguno de los dos, null.
    /// </summary>
    protected static async Task<string?> DetalleRechazoAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        try
        {
            var rechazo = JsonSerializer.Deserialize<Rechazo>(
                await respuesta.Content.ReadAsStringAsync(cancelacion), JsonSerializerOptions.Web);
            var detalle = rechazo?.Observacion ?? string.Join(' ', rechazo?.Errors ?? []);
            return string.IsNullOrWhiteSpace(detalle) ? null : detalle;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Rechazo(string? Observacion, List<string>? Errors);
}
