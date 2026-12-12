using System.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Infraestructura.services;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Agrega a cada llamada el token de servicio de Quirófano.</summary>
public sealed class TokenServicioHandler(TokensDeServicio tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokens.ObtenerAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
        return await base.SendAsync(request, cancellationToken);
    }
}
