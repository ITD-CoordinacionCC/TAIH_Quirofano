using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Almacén: aviso del material usado (ENV-012), en { data: { type, attributes } }.</summary>
public sealed class AlmacenCliente(HttpClient cliente) : ClienteModulo(cliente), IAlmacenCliente
{
    public const string RutaConsumos = "api/consumos";
    private const string Tipo = "consumoAlmacen";
    private const string ModuloOrigen = "QX";

    /// <summary>
    /// 201, o 200 si ya lo tenía por la misma claveOrigen, con su folioConsumo. 404: el artículo no
    /// existe (valor null). Un 400 o cualquier otra falla es "sin respuesta": los datos ya se validaron.
    /// </summary>
    public Task<RespuestaModulo<string>> AvisarConsumoAsync(ConsumoAlmacen consumo, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaConsumos)
            {
                Content = JsonContent.Create(new Peticion(new Datos(Tipo, new Consumo(
                    ModuloOrigen, consumo.ClaveOrigen, consumo.FolioReferencia, [new Articulo(consumo.ClaveArticulo, consumo.Cantidad)])))),
            },
            InterpretarAsync,
            cancelacion);

    private static async Task<RespuestaModulo<string>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<string>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }

        try
        {
            var folio = (await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion))?.Data?.Attributes?.FolioConsumo;
            return string.IsNullOrWhiteSpace(folio) ? RespuestaModulo<string>.SinRespuesta() : RespuestaModulo<string>.Exito(folio);
        }
        catch (JsonException)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }
    }

    private sealed record Peticion(Datos Data);

    private sealed record Datos(string Type, Consumo Attributes);

    private sealed record Consumo(string ModuloOrigen, Guid ClaveOrigen, string FolioReferencia, List<Articulo> Articulos);

    private sealed record Articulo(string ClaveArticulo, int Cantidad);

    private sealed record Respuesta(DatosRespuesta? Data);

    private sealed record DatosRespuesta(FolioRespuesta? Attributes);

    private sealed record FolioRespuesta(string? FolioConsumo);
}
