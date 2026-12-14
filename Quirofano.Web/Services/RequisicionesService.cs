using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/requisiciones (QX-18).</summary>
public sealed class RequisicionesService(HttpClient cliente) : ClienteApi(cliente)
{
    /// <summary>QX-18.1: manda quién pide y solo los renglones con algún dato.</summary>
    public Task<ResultadoApi<RequisicionModel>> PedirAsync(
        Guid? solicitanteUuid, RequisicionForm requisicion, CancellationToken cancelacion) =>
        EnviarAsync<RequisicionModel>(new HttpRequestMessage(HttpMethod.Post, Constantes.RutaRequisiciones)
        {
            Content = Cuerpo(Constantes.TipoRequisicion, new Requisicion(
                solicitanteUuid,
                requisicion.Articulos.Where(a => !a.Vacio).Select(a => new ArticuloRequisicionModel(a.ClaveArticulo, a.Cantidad)).ToList())),
        }, cancelacion);

    private sealed record Requisicion(Guid? SolicitanteUuid, List<ArticuloRequisicionModel> Articulos);
}
