using System.Net;

namespace Quirofano.Web.Test.Helpers;

public enum FallaApi
{
    SinConexion,
    TiempoAgotado,
    Indisponible,
    DemasiadasPeticiones,
}

/// <summary>Reemplaza a la API en las pruebas de falla: nunca llega a un servidor.</summary>
public sealed class ApiFallaHandler : HttpMessageHandler
{
    public FallaApi Falla { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Falla switch
        {
            FallaApi.SinConexion => throw new HttpRequestException("La API no responde."),
            FallaApi.TiempoAgotado => throw new TaskCanceledException("Se agotó el tiempo de espera."),
            FallaApi.Indisponible => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)),
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)),
        };
}
