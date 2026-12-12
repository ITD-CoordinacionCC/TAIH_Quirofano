using System.Net;
using System.Text;
using System.Text.Json;

namespace Quirofano.Api.Test.Helpers;

/// <summary>
/// POST /connect/token de Seguridad (v1.3, sección 5): da el token de servicio a la aplicación de
/// Quirófano. Quirofano.Web.Test enlaza este mismo archivo.
/// </summary>
public sealed class SeguridadFalsa : HttpMessageHandler
{
    private const int VigenciaSegundos = 3600;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var esperado = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{TokenSeguridad.ClientId}:{TokenSeguridad.SecretoCliente}"));
        var formulario = await request.Content!.ReadAsStringAsync(cancellationToken);
        if (request.RequestUri!.AbsolutePath != "/connect/token" || request.Headers.Authorization?.Parameter != esperado
            || formulario != "grant_type=client_credentials")
        {
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);
        }

        var token = new TokenSeguridad { Sujeto = TokenSeguridad.ClientId, Rol = "SERVICIO" }.Firmar();
        var cuerpo = JsonSerializer.Serialize(new { access_token = token, token_type = "Bearer", expires_in = VigenciaSegundos });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };
    }
}
