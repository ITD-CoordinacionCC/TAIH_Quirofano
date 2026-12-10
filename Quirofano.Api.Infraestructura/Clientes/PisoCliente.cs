using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Piso Hospitalario: reserva de la cama de recuperación (ENV-014).</summary>
public sealed class PisoCliente(HttpClient cliente) : ClienteModulo(cliente), IPisoCliente
{
    public const string RutaReservas = "api/reservas-cama";
    private const string TipoReserva = "reservaCama";
    private const string ModuloOrigen = "QX";
    private const string Servicio = "RECUPERACION_QUIRURGICA";

    public Task<RespuestaModulo<string>> ReservarCamaAsync(PedidoCama pedido, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaReservas)
            {
                Content = JsonContent.Create(new Peticion(new Datos(TipoReserva, new Reserva(
                    ModuloOrigen, pedido.ClaveOrigen, pedido.FolioCirugia, pedido.PacienteUuid, Servicio, pedido.FechaIngresoEstimada)))),
            },
            InterpretarAsync,
            cancelacion);

    /// <summary>
    /// 409: el paciente ya está hospitalizado; la cirugía se programa sin reserva (equipo.md,
    /// "Piso Hospitalario"). Cualquier otra falla es "sin respuesta".
    /// </summary>
    private static async Task<RespuestaModulo<string>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            return RespuestaModulo<string>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }

        try
        {
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion);
            var folio = cuerpo?.Data?.Attributes?.FolioReserva;
            return string.IsNullOrWhiteSpace(folio) ? RespuestaModulo<string>.SinRespuesta() : RespuestaModulo<string>.Exito(folio);
        }
        catch (JsonException)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }
    }

    private sealed record Peticion(Datos Data);

    private sealed record Datos(string Type, Reserva Attributes);

    private sealed record Reserva(
        string ModuloOrigen, Guid ClaveOrigen, string FolioReferencia, Guid PacienteUuid, string Servicio, DateTime FechaIngresoEstimada);

    private sealed record Respuesta(DatosRespuesta? Data);

    private sealed record DatosRespuesta(ReservaRespuesta? Attributes);

    private sealed record ReservaRespuesta(string? FolioReserva, string? Estado);
}
