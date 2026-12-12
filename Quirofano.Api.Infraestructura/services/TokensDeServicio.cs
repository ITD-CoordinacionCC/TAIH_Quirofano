using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Infraestructura.services;

/// <summary>
/// El token con el que Quirófano llama a otros módulos: lo da Seguridad por client_credentials
/// (v1.3, sección 5), se guarda y se pide otro poco antes de que venza. Si Seguridad no lo da,
/// lanza HttpRequestException, que el cliente del módulo trata como un módulo que no respondió.
/// </summary>
public sealed class TokensDeServicio(IHttpClientFactory clientes, IOptions<OpcionesSeguridad> opciones, TimeProvider reloj)
    : IDisposable
{
    public const string ClienteHttp = "Seguridad";
    private const string Ruta = "connect/token";
    private const string SinToken = "Seguridad Informática no dio el token de servicio.";

    /// <summary>Con cuánta anticipación se pide el siguiente.</summary>
    private static readonly TimeSpan Margen = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim candado = new(1, 1);
    private string token = string.Empty;
    private DateTimeOffset renovarEn = DateTimeOffset.MinValue;

    public async Task<string> ObtenerAsync(CancellationToken cancelacion)
    {
        await candado.WaitAsync(cancelacion);
        try
        {
            if (reloj.GetUtcNow() >= renovarEn)
            {
                var pedido = reloj.GetUtcNow();
                var respuesta = await PedirAsync(cancelacion);
                token = respuesta.AccessToken!;
                renovarEn = pedido + TimeSpan.FromSeconds(respuesta.ExpiresIn) - Margen;
            }

            return token;
        }
        finally
        {
            candado.Release();
        }
    }

    public void Dispose() => candado.Dispose();

    private async Task<RespuestaToken> PedirAsync(CancellationToken cancelacion)
    {
        var seguridad = opciones.Value;
        using var cliente = clientes.CreateClient(ClienteHttp);
        using var peticion = new HttpRequestMessage(HttpMethod.Post, Ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{seguridad.ClientId}:{seguridad.ClientSecret}")));
        peticion.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using var respuesta = await cliente.SendAsync(peticion, cancelacion);
        respuesta.EnsureSuccessStatusCode();
        try
        {
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaToken>(cancelacion);
            return cuerpo?.AccessToken is null ? throw new HttpRequestException(SinToken) : cuerpo;
        }
        catch (JsonException error)
        {
            throw new HttpRequestException(SinToken, error);
        }
    }

    private sealed record RespuestaToken(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
