using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/requisiciones (QX-18).</summary>
public sealed class RequisicionesService(HttpClient cliente) : ClienteApi(cliente)
{
    public Task<ResultadoApi<List<RequisicionModel>>> ConsultarAsync(CancellationToken cancelacion) =>
        EnviarAsync<List<RequisicionModel>>(new HttpRequestMessage(HttpMethod.Get, Constantes.RutaRequisiciones), cancelacion);

    /// <summary>QX-18.1: manda solo los renglones con algún dato.</summary>
    public Task<ResultadoApi<RequisicionModel>> PedirAsync(RequisicionForm requisicion, CancellationToken cancelacion) =>
        EnviarAsync<RequisicionModel>(new HttpRequestMessage(HttpMethod.Post, Constantes.RutaRequisiciones)
        {
            Content = Cuerpo(Constantes.TipoRequisicion, new Requisicion(
                requisicion.SolicitanteUuid,
                requisicion.Articulos.Where(a => !a.Vacio).Select(a => new ArticuloRequisicionModel(a.ClaveArticulo, a.Cantidad, a.Unidad)).ToList())),
        }, cancelacion);

    private sealed record Requisicion(Guid? SolicitanteUuid, List<ArticuloRequisicionModel> Articulos);
}
