using System.Net.Http.Json;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Base de los clientes HTTP tipados de la API interna: envía y convierte la respuesta.</summary>
public abstract class ClienteApi(HttpClient cliente)
{
    private const string TipoJson = "application/json";

    protected static JsonContent Cuerpo<T>(string tipo, T atributos) =>
        JsonContent.Create(new PeticionApi<T>(new DatosApi<T>(tipo, atributos)));

    protected async Task<ResultadoApi<T>> EnviarAsync<T>(HttpRequestMessage peticion, CancellationToken cancelacion)
    {
        using (peticion)
        {
            try
            {
                using var respuesta = await cliente.SendAsync(peticion, cancelacion);
                return await InterpretarAsync<T>(respuesta, cancelacion);
            }
            catch (HttpRequestException)
            {
                return NoDisponible<T>();
            }
            catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
            {
                return NoDisponible<T>();
            }
        }
    }

    /// <summary>Con un error de la API se muestran sus detail; sin cuerpo de error, un aviso general.</summary>
    private static async Task<ResultadoApi<T>> InterpretarAsync<T>(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.IsSuccessStatusCode)
        {
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaApi<T>>(cancelacion);
            return ResultadoApi<T>.Exito(cuerpo!.Data.Attributes);
        }

        var errores = respuesta.Content.Headers.ContentType?.MediaType == TipoJson
            ? await respuesta.Content.ReadFromJsonAsync<ErroresApi>(cancelacion)
            : null;
        return errores is null ? NoDisponible<T>() : ResultadoApi<T>.Fallo(errores.Errors.ConvertAll(error => error.Detail));
    }

    private static ResultadoApi<T> NoDisponible<T>() => ResultadoApi<T>.Fallo([Constantes.ServicioNoDisponible]);

    private sealed record PeticionApi<T>(DatosApi<T> Data);
}
