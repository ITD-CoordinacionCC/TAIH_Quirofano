using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.PedirReposicion;
using Quirofano.Api.Presenters.Queries.ConsultarRequisiciones;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Pedidos de reposición de material e instrumental a Almacén (QX-18), del jefe de quirófano.</summary>
[Route("api/interna/requisiciones")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.PedirReposicion)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class RequisicionesController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Los 50 pedidos más recientes, con el folio y el estado que dio Almacén.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<RequisicionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarRequisicionesQuery(), cancelacion), TiposRespuesta.Requisiciones);

    /// <summary>
    /// QX-18.1: pide la reposición a Almacén (ENV-011) y, si la recibe, guarda el pedido con su
    /// folio. 400 sin artículos, con cantidades no mayores a 0 o datos que faltan (QX-18.2); 404 si
    /// Almacén no tiene un artículo; 503 si no lo recibe, y entonces no se guarda.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<RequisicionResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Pedir([FromBody] DataRequest<RegistrarRequisicionRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new PedirReposicionCommand(peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.Requisicion,
            StatusCodes.Status201Created);
}
