using System.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Infraestructura.services;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Agrega el token de servicio de Quirófano a cada llamada a otro módulo.</summary>
public sealed class TokenServicioHandler(GeneradorTokenServicio generador) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, generador.Generar());
        return base.SendAsync(request, cancellationToken);
    }
}
