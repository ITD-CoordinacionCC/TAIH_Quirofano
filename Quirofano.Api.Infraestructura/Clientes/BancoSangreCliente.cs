using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Banco de Sangre, convención v0.3.0: JSON sin "data" (ENV-005 a ENV-009).</summary>
public sealed class BancoSangreCliente(HttpClient cliente) : ClienteModulo(cliente), IBancoSangreCliente
{
    public const string RutaSolicitudes = "api/v1/solicitudes";
    public const string RutaDisponibilidad = "api/v1/disponibilidad";
    public const string RutaEntregas = "api/v1/entregas";

    /// <summary>Respuestas con que Banco de Sangre rechaza la unidad: no es de esa entrega o los datos no son válidos.</summary>
    private static readonly List<HttpStatusCode> Rechazos = [HttpStatusCode.BadRequest, HttpStatusCode.NotFound, HttpStatusCode.Conflict];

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

    /// <summary>ENV-005: el componente es obligatorio; el grupo y el Rh se mandan juntos o no se mandan.</summary>
    public Task<RespuestaModulo<int?>> ConsultarDisponibilidadAsync(ConsultaDisponibilidad consulta, CancellationToken cancelacion)
    {
        var ruta = $"{RutaDisponibilidad}?componente={Uri.EscapeDataString(consulta.Componente)}";
        if (consulta.Grupo is not null && consulta.Rh is not null)
        {
            ruta += $"&grupo={Uri.EscapeDataString(consulta.Grupo)}&rh={Uri.EscapeDataString(consulta.Rh)}";
        }

        return EnviarAsync(new HttpRequestMessage(HttpMethod.Get, ruta), InterpretarDisponibilidadAsync, cancelacion);
    }

    /// <summary>Un 200 trae disponibles (0 es cero confirmado); un 400, un 503 o cualquier otra falla es "sin respuesta".</summary>
    private static async Task<RespuestaModulo<int?>> InterpretarDisponibilidadAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<int?>.SinRespuesta();
        }

        try
        {
            var disponibles = (await respuesta.Content.ReadFromJsonAsync<DisponibilidadRespuesta>(cancelacion))?.Disponibles;
            return disponibles is >= 0 ? RespuestaModulo<int?>.Exito(disponibles) : RespuestaModulo<int?>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<int?>.SinRespuesta();
        }
    }

    /// <summary>ENV-008: el adicional va sobre el folio de la reserva; 201 o 200 traen el folio del adicional.</summary>
    public Task<RespuestaModulo<string>> PedirAdicionalAsync(string folioReserva, PedidoAdicionalSangre pedido, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, $"{RutaSolicitudes}/{Uri.EscapeDataString(folioReserva)}/adicionales")
            {
                Content = JsonContent.Create(pedido),
            },
            InterpretarAsync,
            cancelacion);

    /// <summary>ENV-007: 200 si la acepta; 409 si la solicitud ya se entregó completa y no queda nada que liberar.</summary>
    public Task<RespuestaModulo<bool>> CancelarSolicitudAsync(string folio, CancelacionSangre cancelacion, CancellationToken token) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, $"{RutaSolicitudes}/{Uri.EscapeDataString(folio)}/cancelacion")
            {
                Content = JsonContent.Create(cancelacion),
            },
            (respuesta, _) => Task.FromResult(
                respuesta.IsSuccessStatusCode || respuesta.StatusCode == HttpStatusCode.Conflict
                    ? RespuestaModulo<bool>.Exito(true)
                    : RespuestaModulo<bool>.SinRespuesta()),
            token);

    /// <summary>ENV-009: una llamada por unidad; cualquier 2xx es éxito. informadoEn va en UTC con "Z".</summary>
    public Task<RespuestaModulo<bool>> AvisarTransfusionAsync(TransfusionSangre transfusion, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(
                HttpMethod.Post,
                $"{RutaEntregas}/{Uri.EscapeDataString(transfusion.FolioEntrega)}/unidades/{transfusion.UnidadUid}/destinos")
            {
                Content = JsonContent.Create(new DestinoUnidad(transfusion.IdOperacionOrigen, Consumos.DestinoTransfundida, transfusion.InformadoEnUtc)),
            },
            (respuesta, _) => Task.FromResult(respuesta switch
            {
                { IsSuccessStatusCode: true } => RespuestaModulo<bool>.Exito(true),
                _ when Rechazos.Contains(respuesta.StatusCode) => RespuestaModulo<bool>.Exito(false),
                _ => RespuestaModulo<bool>.SinRespuesta(),
            }),
            cancelacion);

    private sealed record DestinoUnidad(Guid IdOperacionOrigen, string Destino, DateTime InformadoEn);

    private sealed record SolicitudSangreRespuesta(string? Folio, string? Estado);

    private sealed record DisponibilidadRespuesta(int? Disponibles);
}
