using System.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Infraestructura.services;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Agrega a cada llamada el token de servicio de Quirófano que corresponde al módulo destino.</summary>
public sealed class TokenServicioHandler(GeneradorTokenServicio generador, string modulo) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, generador.Generar(modulo));
        return base.SendAsync(request, cancellationToken);
    }
}
