using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>
/// Almacén: requisición de reposición (ENV-011) y consulta del catálogo (ENV-013), en
/// { data: { type, attributes } }.
/// </summary>
public sealed class AlmacenCliente(HttpClient cliente) : ClienteModulo(cliente), IAlmacenCliente
{
    public const string RutaArticulos = "api/articulos";
    public const string RutaRequisiciones = "api/requisiciones";
    private const string TipoRequisicion = "requisicion";
    private const string ModuloOrigen = "QX";

    /// <summary>
    /// 201, o 200 si ya la tenía por la misma claveOrigen, con su folio y estado. folioReferencia va
    /// en null: es reposición del área, no de una cirugía. 404: un artículo no existe (valor null).
    /// Un 400 o cualquier otra falla es "sin respuesta": los datos ya se validaron.
    /// </summary>
    public Task<RespuestaModulo<RequisicionRecibida>> PedirReposicionAsync(RequisicionParaAlmacen requisicion, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaRequisiciones)
            {
                Content = JsonContent.Create(new PeticionRequisicion(new DatosRequisicion(TipoRequisicion, new Requisicion(
                    ModuloOrigen, requisicion.ClaveOrigen, null, requisicion.SolicitanteUuid,
                    requisicion.Articulos.ConvertAll(a => new ArticuloRequisicion(a.ClaveArticulo, a.Cantidad, a.Unidad)))))),
            },
            InterpretarRequisicionAsync,
            cancelacion);

    private static async Task<RespuestaModulo<RequisicionRecibida>> InterpretarRequisicionAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<RequisicionRecibida>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<RequisicionRecibida>.SinRespuesta();
        }

        try
        {
            var recibida = (await respuesta.Content.ReadFromJsonAsync<RespuestaRequisicion>(cancelacion))?.Data?.Attributes;
            return recibida is { FolioRequisicion: { Length: > 0 } folio, Estado: { Length: > 0 } estado }
                ? RespuestaModulo<RequisicionRecibida>.Exito(new RequisicionRecibida(folio, estado))
                : RespuestaModulo<RequisicionRecibida>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<RequisicionRecibida>.SinRespuesta();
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

    private sealed record PeticionRequisicion(DatosRequisicion Data);

    private sealed record DatosRequisicion(string Type, Requisicion Attributes);

    /// <summary>folioReferencia siempre va presente (null), como pide CONTRATO-HOSPITAL v0.2.</summary>
    private sealed record Requisicion(
        string ModuloOrigen, Guid ClaveOrigen, string? FolioReferencia, Guid SolicitanteUuid, List<ArticuloRequisicion> Articulos);

    private sealed record ArticuloRequisicion(string ClaveArticulo, int Cantidad, string Unidad);

    private sealed record RespuestaRequisicion(DatosRespuestaRequisicion? Data);

    private sealed record DatosRespuestaRequisicion(RequisicionRespuesta? Attributes);

    private sealed record RequisicionRespuesta(string? FolioRequisicion, string? Estado);

    private sealed record RespuestaArticulo(DatosArticulo? Data);

    private sealed record DatosArticulo(ArticuloCatalogo? Attributes);

    private sealed record ArticuloCatalogo(string? ClaveArticulo, string? Tipo);
}
