using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.PedirMedicamentos;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Medicamentos de la cirugía (QX-22): el anestesiólogo los pide a Farmacia.</summary>
[Route("api/interna/cirugias/{folioCirugia}/medicamentos")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.PedirMedicamentos)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class MedicamentosController(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-22.1: pide los medicamentos a Farmacia (ENV-010) y, si los recibe, guarda el folio del
    /// despacho. 400 sin medicamentos, con cantidades no mayores a 0, datos que faltan o si quien
    /// pide no es anestesiólogo del equipo (QX-22.2); 404 si la cirugía no existe; 409 si ya terminó
    /// o está suspendida o cancelada; 503 si Farmacia no lo recibe, y entonces no se guarda.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<DespachoFarmaciaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Pedir(
        string folioCirugia, [FromBody] DataRequest<PedirMedicamentosRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new PedirMedicamentosCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.DespachoFarmacia,
            StatusCodes.Status201Created);
}
