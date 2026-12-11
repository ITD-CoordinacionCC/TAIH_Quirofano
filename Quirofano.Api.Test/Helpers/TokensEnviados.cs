using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Quirofano.Api.Test.Helpers;

/// <summary>Guarda el token con el que la API llamó a cada módulo, antes de que lo reciba el módulo falso.</summary>
public sealed class TokensEnviados
{
    private readonly ConcurrentDictionary<string, string> porCliente = new();

    /// <summary>El token de la última llamada de ese cliente, por ejemplo IFarmaciaCliente.</summary>
    public string De(string cliente) => porCliente[cliente];

    public void Registrar(IServiceCollection servicios) =>
        servicios.ConfigureAll<HttpClientFactoryOptions>(opciones => opciones.HttpMessageHandlerBuilderActions.Add(
            b => b.AdditionalHandlers.Add(new Registro(porCliente, b.Name!))));

    private sealed class Registro(ConcurrentDictionary<string, string> tokens, string cliente) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            tokens[cliente] = request.Headers.Authorization!.Parameter!;
            return base.SendAsync(request, cancellationToken);
        }
    }
}
