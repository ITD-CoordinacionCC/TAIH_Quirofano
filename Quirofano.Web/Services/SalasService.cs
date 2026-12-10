using System.Net.Http.Json;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/salas (QX-01).</summary>
public sealed class SalasService(HttpClient cliente)
{
    private const string TipoJson = "application/json";

    public Task<ResultadoApi<List<SalaModel>>> ConsultarAsync(CancellationToken cancelacion) =>
        EnviarAsync<List<SalaModel>>(new HttpRequestMessage(HttpMethod.Get, Constantes.RutaSalas), cancelacion);

    public Task<ResultadoApi<SalaModel>> RegistrarAsync(RegistroSalaForm sala, CancellationToken cancelacion) =>
        EnviarAsync<SalaModel>(new HttpRequestMessage(HttpMethod.Post, Constantes.RutaSalas)
        {
            Content = JsonContent.Create(new PeticionApi<SalaModel>(
                new DatosApi<SalaModel>(Constantes.TipoSala, new SalaModel(sala.ClaveSala, sala.Nombre, sala.Tipo, sala.Estado)))),
        }, cancelacion);

    public Task<ResultadoApi<SalaModel>> CambiarEstadoAsync(string claveSala, string estado, CancellationToken cancelacion) =>
        EnviarAsync<SalaModel>(new HttpRequestMessage(HttpMethod.Patch, $"{RutaSala(claveSala)}/estado")
        {
            Content = JsonContent.Create(new PeticionApi<EstadoSala>(new DatosApi<EstadoSala>(Constantes.TipoSala, new EstadoSala(estado)))),
        }, cancelacion);

    public Task<ResultadoApi<AccesoSalaModel>> ConsultarAccesoAsync(string claveSala, Guid personalUuid, CancellationToken cancelacion) =>
        EnviarAsync<AccesoSalaModel>(
            new HttpRequestMessage(HttpMethod.Get, $"{RutaSala(claveSala)}/accesos/{personalUuid}"), cancelacion);

    private static string RutaSala(string claveSala) => $"{Constantes.RutaSalas}/{Uri.EscapeDataString(claveSala)}";

    private async Task<ResultadoApi<T>> EnviarAsync<T>(HttpRequestMessage peticion, CancellationToken cancelacion)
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

    private sealed record EstadoSala(string Estado);
}
