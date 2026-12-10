using System.Net;

namespace Quirofano.Web.Test.Helpers;

public enum FallaApi
{
    SinConexion,
    TiempoAgotado,
    Indisponible,
    DemasiadasPeticiones,
}

/// <summary>
/// Reemplaza a la API en las pruebas de falla. Sin falla, pasa la petición a la API de pruebas
/// (para iniciar sesión antes de que la API falle); con falla, nunca llega a un servidor.
/// </summary>
public sealed class ApiFallaHandler(HttpMessageHandler api) : DelegatingHandler(api)
{
    public FallaApi? Falla { get; set; } = FallaApi.SinConexion;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Falla switch
        {
            null => base.SendAsync(request, cancellationToken),
            FallaApi.SinConexion => throw new HttpRequestException("La API no responde."),
            FallaApi.TiempoAgotado => throw new TaskCanceledException("Se agotó el tiempo de espera."),
            FallaApi.Indisponible => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)),
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)),
        };
}
