using System.Net;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de POST api/auth/token.</summary>
public sealed class AutenticacionService(HttpClient cliente)
{
    private const string CampoClientId = "client_id";
    private const string CampoClientSecret = "client_secret";

    private static readonly List<HttpStatusCode> CodigosRechazo = [HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized];

    public async Task<ResultadoLogin> ObtenerTokenAsync(string usuario, string contrasena, CancellationToken cancelacion)
    {
        using var formulario = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            [CampoClientId] = usuario,
            [CampoClientSecret] = contrasena,
        });

        try
        {
            using var respuesta = await cliente.PostAsync(Constantes.RutaToken, formulario, cancelacion);
            return await InterpretarAsync(respuesta, cancelacion);
        }
        catch (HttpRequestException)
        {
            return new ResultadoLogin(EstadoLogin.ServicioNoDisponible);
        }
        catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
        {
            return new ResultadoLogin(EstadoLogin.ServicioNoDisponible);
        }
    }

    private static async Task<ResultadoLogin> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.IsSuccessStatusCode)
        {
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaApi<TokenModel>>(cancelacion);
            return new ResultadoLogin(EstadoLogin.Exitoso, cuerpo!.Data.Attributes);
        }

        return new ResultadoLogin(CodigosRechazo.Contains(respuesta.StatusCode)
            ? EstadoLogin.CredencialesInvalidas
            : EstadoLogin.ServicioNoDisponible);
    }
}
