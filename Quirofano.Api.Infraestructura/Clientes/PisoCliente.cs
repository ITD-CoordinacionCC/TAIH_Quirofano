using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Piso Hospitalario: reserva de la cama de recuperación (ENV-014) y entrega del paciente (ENV-015).</summary>
public sealed class PisoCliente(HttpClient cliente) : ClienteModulo(cliente), IPisoCliente
{
    public const string RutaReservas = "api/reservas-cama";
    public const string RutaIngresos = "api/ingresos-postoperatorios";
    private const string TipoReserva = "reservaCama";
    private const string TipoIngreso = "ingresoPostoperatorio";

    private static readonly Dictionary<HttpStatusCode, string> RechazosIngreso = new()
    {
        [HttpStatusCode.NotFound] = CodigosError.ReservaCamaNoEncontrada,
        [HttpStatusCode.Conflict] = CodigosError.ReservaCamaRechazada,
    };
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

    /// <summary>folioReserva va en null si el paciente ya estaba hospitalizado y no hubo reserva (ENV-015).</summary>
    public Task<RespuestaModulo<ResultadoIngreso>> EntregarPacienteAsync(IngresoPostoperatorio ingreso, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaIngresos)
            {
                Content = JsonContent.Create(new PeticionIngreso(new DatosIngreso(TipoIngreso, new Ingreso(
                    ModuloOrigen,
                    ingreso.Cirugia.Clave,
                    ingreso.Cirugia.Folio,
                    ingreso.Cirugia.FolioReservaCama,
                    ingreso.Cirugia.PacienteUuid,
                    ingreso.Cirugia.Procedimiento,
                    ingreso.TipoAnestesia,
                    ingreso.HoraSalidaSala,
                    ingreso.Indicaciones,
                    ingreso.EntregadoPorUuid)))),
            },
            InterpretarIngresoAsync,
            cancelacion);

    /// <summary>
    /// 404: la reserva de cama no existe; 409: la reserva fue rechazada. Cualquier otra falla, o
    /// un 201 sin folio, es "sin respuesta".
    /// </summary>
    private static async Task<RespuestaModulo<ResultadoIngreso>> InterpretarIngresoAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (RechazosIngreso.TryGetValue(respuesta.StatusCode, out var rechazo))
        {
            return RespuestaModulo<ResultadoIngreso>.Exito(new ResultadoIngreso(null, rechazo));
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<ResultadoIngreso>.SinRespuesta();
        }

        try
        {
            var folio = (await respuesta.Content.ReadFromJsonAsync<RespuestaIngreso>(cancelacion))?.Data?.Attributes?.FolioIngreso;
            return string.IsNullOrWhiteSpace(folio)
                ? RespuestaModulo<ResultadoIngreso>.SinRespuesta()
                : RespuestaModulo<ResultadoIngreso>.Exito(new ResultadoIngreso(folio, null));
        }
        catch (JsonException)
        {
            return RespuestaModulo<ResultadoIngreso>.SinRespuesta();
        }
    }

    private sealed record PeticionIngreso(DatosIngreso Data);

    private sealed record DatosIngreso(string Type, Ingreso Attributes);

    private sealed record Ingreso(
        string ModuloOrigen,
        Guid ClaveOrigen,
        string FolioReferencia,
        string? FolioReserva,
        Guid PacienteUuid,
        string ProcedimientoRealizado,
        string TipoAnestesia,
        DateTime HoraSalidaSala,
        string IndicacionesPostoperatorias,
        Guid EntregadoPorUuid);

    private sealed record RespuestaIngreso(DatosRespuestaIngreso? Data);

    private sealed record DatosRespuestaIngreso(IngresoRespuesta? Attributes);

    private sealed record IngresoRespuesta(string? FolioIngreso, string? Estado);

    private sealed record Peticion(Datos Data);

    private sealed record Datos(string Type, Reserva Attributes);

    private sealed record Reserva(
        string ModuloOrigen, Guid ClaveOrigen, string FolioReferencia, Guid PacienteUuid, string Servicio, DateTime FechaIngresoEstimada);

    private sealed record Respuesta(DatosRespuesta? Data);

    private sealed record DatosRespuesta(ReservaRespuesta? Attributes);

    private sealed record ReservaRespuesta(string? FolioReserva, string? Estado);
}
