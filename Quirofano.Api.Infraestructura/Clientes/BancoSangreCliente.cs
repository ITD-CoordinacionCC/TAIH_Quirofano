using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Banco de Sangre, convención v0.3.0: JSON sin "data" (ENV-006).</summary>
public sealed class BancoSangreCliente(HttpClient cliente) : ClienteModulo(cliente), IBancoSangreCliente
{
    public const string RutaSolicitudes = "api/v1/solicitudes";

    public Task<RespuestaModulo<string>> SolicitarSangreAsync(PedidoSangre pedido, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaSolicitudes) { Content = JsonContent.Create(pedido) },
            InterpretarAsync,
            cancelacion);

    /// <summary>201 es un pedido nuevo y 200 un reenvío con el mismo uidSolicitudOrigen; los dos traen el folio.</summary>
    private static async Task<RespuestaModulo<string>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }

        try
        {
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<SolicitudSangreRespuesta>(cancelacion);
            return string.IsNullOrWhiteSpace(cuerpo?.Folio)
                ? RespuestaModulo<string>.SinRespuesta()
                : RespuestaModulo<string>.Exito(cuerpo.Folio);
        }
        catch (JsonException)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }
    }

    private sealed record SolicitudSangreRespuesta(string? Folio, string? Estado);
}
