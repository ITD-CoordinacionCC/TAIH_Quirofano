using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>
/// Almacén: solicitud de insumos para la reposición (ENV-011), en JSON plano, y consulta del
/// catálogo (ENV-013), en { data: { type, attributes } }.
/// </summary>
public sealed class AlmacenCliente(HttpClient cliente, IOptions<OpcionesAlmacen> opciones) : ClienteModulo(cliente), IAlmacenCliente
{
    public const string RutaArticulos = "api/articulos";
    public const string RutaSolicitudes = "api/solicitudes-insumos";
    private const string Prioridad = "NORMAL";

    /// <summary>
    /// 201 al crearla, o 200 si ya la tenía con ese borradorId: en los dos casos, su id y su folio.
    /// Un 409 (el borrador ya llegó con otros datos) o cualquier otra falla es "sin respuesta".
    /// </summary>
    public Task<RespuestaModulo<SolicitudRecibida>> PedirReposicionAsync(SolicitudInsumos solicitud, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaSolicitudes)
            {
                Content = JsonContent.Create(new Solicitud(
                    solicitud.BorradorId, opciones.Value.AreaSolicitanteId, opciones.Value.ModuloOrigen, Prioridad,
                    solicitud.Partidas, null)),
            },
            InterpretarSolicitudAsync,
            cancelacion);

    private static async Task<RespuestaModulo<SolicitudRecibida>> InterpretarSolicitudAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.OK))
        {
            return RespuestaModulo<SolicitudRecibida>.SinRespuesta();
        }

        try
        {
            var recibida = await respuesta.Content.ReadFromJsonAsync<RespuestaSolicitud>(cancelacion);
            return recibida is { Id: { } id, Folio: { Length: > 0 } folio }
                ? RespuestaModulo<SolicitudRecibida>.Exito(new SolicitudRecibida(id, folio))
                : RespuestaModulo<SolicitudRecibida>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<SolicitudRecibida>.SinRespuesta();
        }
    }

    /// <summary>200 con el artículo; 404: no existe (valor null). Cualquier otra falla es "sin respuesta".</summary>
    public Task<RespuestaModulo<ArticuloAlmacen>> ConsultarArticuloAsync(string claveArticulo, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Get, $"{RutaArticulos}/{Uri.EscapeDataString(claveArticulo)}"),
            InterpretarArticuloAsync,
            cancelacion);

    private static async Task<RespuestaModulo<ArticuloAlmacen>> InterpretarArticuloAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<ArticuloAlmacen>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<ArticuloAlmacen>.SinRespuesta();
        }

        try
        {
            var articulo = (await respuesta.Content.ReadFromJsonAsync<RespuestaArticulo>(cancelacion))?.Data?.Attributes;
            return articulo is { ClaveArticulo: not null, Tipo: not null }
                ? RespuestaModulo<ArticuloAlmacen>.Exito(new ArticuloAlmacen(articulo.ClaveArticulo, articulo.Tipo))
                : RespuestaModulo<ArticuloAlmacen>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<ArticuloAlmacen>.SinRespuesta();
        }
    }

    /// <summary>requeridaPara siempre va presente (null), como pide CONTRATO-HOSPITAL v0.2.</summary>
    private sealed record Solicitud(
        Guid BorradorId, Guid AreaSolicitanteId, string ModuloOrigen, string Prioridad, List<PartidaInsumo> Partidas,
        DateTimeOffset? RequeridaPara);

    private sealed record RespuestaSolicitud(Guid? Id, string? Folio);

    private sealed record RespuestaArticulo(DatosArticulo? Data);

    private sealed record DatosArticulo(ArticuloCatalogo? Attributes);

    private sealed record ArticuloCatalogo(string? ClaveArticulo, string? Tipo);
}
