using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarConsumo;
using Quirofano.Api.Presenters.Queries.ConsultarConsumos;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Consumos de la cirugía (QX-10): la circulante registra material, medicamentos y unidades de sangre.</summary>
[Route("api/interna/cirugias/{folioCirugia}/consumos")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.RegistrarConsumos)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class ConsumosController(ISender sender) : ControladorBase(sender)
{
    /// <summary>La cirugía, sus circulantes y los consumos registrados.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<ConsumosCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarConsumosQuery(folioCirugia), cancelacion), TiposRespuesta.ConsumosCirugia);

    /// <summary>
    /// QX-10.1: registra el consumo y avisa a quien lo maneja: el material a Almacén (ENV-012) y la
    /// unidad de sangre a Banco de Sangre (ENV-009); el medicamento solo se registra. Responde 400 si
    /// faltan datos, la circulante no es del equipo o Banco de Sangre rechaza la unidad; 404 si el
    /// artículo no existe en Almacén; 409 si la cirugía no está en curso ni terminada o la unidad ya
    /// se registró; 503 si el módulo no lo recibe, y entonces no se guarda.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<ConsumoResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar(
        string folioCirugia, [FromBody] DataRequest<RegistrarConsumoRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RegistrarConsumoCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.Consumo,
            StatusCodes.Status201Created);
}
