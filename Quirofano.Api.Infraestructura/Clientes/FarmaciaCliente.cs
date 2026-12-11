using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Farmacia: pedido del kit quirúrgico de medicamentos (ENV-010, su FAR-6), en { data: { type, attributes } }.</summary>
public sealed class FarmaciaCliente(HttpClient cliente) : ClienteModulo(cliente), IFarmaciaCliente
{
    public const string RutaDespachos = "api/despachos-hospitalarios";
    private const string Tipo = "despachoHospitalario";
    private const string ModuloOrigen = "QX";

    /// <summary>
    /// 201, o 200 si ya lo tenía por el mismo folioReferencia, con el folio del despacho y su
    /// estado. Cualquier otra falla es "sin respuesta": los datos ya se validaron.
    /// </summary>
    public Task<RespuestaModulo<DespachoRecibido>> PedirKitAsync(PedidoFarmacia pedido, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaDespachos)
            {
                Content = JsonContent.Create(new Peticion(new Datos(Tipo, new Despacho(
                    ModuloOrigen, pedido.FolioReferencia, pedido.PacienteUuid, pedido.PersonalUuid, DespachosFarmacia.TipoDespacho,
                    pedido.ClaveSala, DespachosFarmacia.Prioridad, pedido.AlergiasValidadas,
                    pedido.Medicamentos.ConvertAll(m => new Partida(m.ClaveMedicamento, m.Dosis, m.ViaAdministracion, null, m.Cantidad)))))),
            },
            InterpretarAsync,
            cancelacion);

    private static async Task<RespuestaModulo<DespachoRecibido>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<DespachoRecibido>.SinRespuesta();
        }

        try
        {
            var despacho = (await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion))?.Data?.Attributes;
            return despacho is { FolioDespacho: { Length: > 0 } folio, Estado: { Length: > 0 } estado }
                ? RespuestaModulo<DespachoRecibido>.Exito(new DespachoRecibido(folio, estado))
                : RespuestaModulo<DespachoRecibido>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<DespachoRecibido>.SinRespuesta();
        }
    }

    private sealed record Peticion(Datos Data);

    private sealed record Datos(string Type, Despacho Attributes);

    private sealed record Despacho(
        string ModuloOrigen, string FolioReferencia, Guid PacienteUuid, Guid PersonalUuid, string TipoDespacho,
        string CamaOSala, string Prioridad, bool AlergiasValidadasExpediente, List<Partida> Partidas);

    /// <summary>frecuenciaHoras siempre va presente (null): en la cirugía no hay horario de dosis.</summary>
    private sealed record Partida(
        string ClaveMedicamento, string Dosis, string ViaAdministracion, int? FrecuenciaHoras, int CantidadSolicitada);

    private sealed record Respuesta(DatosRespuesta? Data);

    private sealed record DatosRespuesta(DespachoRespuesta? Attributes);

    private sealed record DespachoRespuesta(string? FolioDespacho, string? Estado);
}
