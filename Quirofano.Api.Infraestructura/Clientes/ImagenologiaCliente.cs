using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Imagenología: pedir un estudio durante la cirugía (ENV-016) y consultarlo (ENV-017), en { data: { type, attributes } }.</summary>
public sealed class ImagenologiaCliente(HttpClient cliente) : ClienteModulo(cliente), IImagenologiaCliente
{
    public const string RutaSolicitudes = "api/solicitudes";
    private const string Tipo = "solicitudEstudio";
    private const string ModuloOrigen = "QX";

    /// <summary>201, o 200 si ya la tenía por la misma claveOrigen, con su folioSolicitud. Un 400 o cualquier otra falla es "sin respuesta".</summary>
    public Task<RespuestaModulo<string>> SolicitarEstudioAsync(SolicitudEstudioImagen solicitud, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaSolicitudes)
            {
                Content = JsonContent.Create(new Peticion(new Datos<Solicitud>(Tipo, new Solicitud(
                    ModuloOrigen,
                    solicitud.ClaveOrigen,
                    solicitud.FolioReferencia,
                    solicitud.PacienteUuid,
                    solicitud.Estudio,
                    EstudiosImagen.Prioridad,
                    solicitud.MedicoSolicitanteUuid,
                    solicitud.Indicaciones)))),
            },
            InterpretarSolicitudAsync,
            cancelacion);

    public Task<RespuestaModulo<EstadoEstudioImagen>> ConsultarEstudioAsync(string folioSolicitud, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Get, $"{RutaSolicitudes}/{Uri.EscapeDataString(folioSolicitud)}"),
            InterpretarConsultaAsync,
            cancelacion);

    private static async Task<RespuestaModulo<string>> InterpretarSolicitudAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        var atributos = await LeerAsync(respuesta, cancelacion);
        return string.IsNullOrWhiteSpace(atributos?.FolioSolicitud)
            ? RespuestaModulo<string>.SinRespuesta()
            : RespuestaModulo<string>.Exito(atributos.FolioSolicitud);
    }

    /// <summary>404: Imagenología no conoce el folio (valor null). Sin estudio ni estado es "sin respuesta".</summary>
    private static async Task<RespuestaModulo<EstadoEstudioImagen>> InterpretarConsultaAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<EstadoEstudioImagen>.Exito(null);
        }

        var atributos = await LeerAsync(respuesta, cancelacion);
        return atributos is { Estudio: { } estudio, Estado: { } estado }
            ? RespuestaModulo<EstadoEstudioImagen>.Exito(new EstadoEstudioImagen(estudio, estado, atributos.FechaActualizacion))
            : RespuestaModulo<EstadoEstudioImagen>.SinRespuesta();
    }

    private static async Task<Atributos?> LeerAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            return null;
        }

        try
        {
            return (await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion))?.Data?.Attributes;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Peticion(Datos<Solicitud> Data);

    private sealed record Datos<T>(string Type, T Attributes);

    private sealed record Solicitud(
        string ModuloOrigen,
        Guid ClaveOrigen,
        string FolioReferencia,
        Guid PacienteUuid,
        string Estudio,
        string Prioridad,
        Guid MedicoSolicitanteUuid,
        string Indicaciones);

    private sealed record Respuesta(DatosRespuesta? Data);

    private sealed record DatosRespuesta(Atributos? Attributes);

    private sealed record Atributos(string? FolioSolicitud, string? Estudio, string? Estado, DateTime? FechaActualizacion);
}
