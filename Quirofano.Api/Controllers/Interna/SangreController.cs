using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.PedirSangre;
using Quirofano.Api.Presenters.Queries.ConsultarSangre;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Sangre durante la cirugía (QX-11): el anestesiólogo pide más a Banco de Sangre, además de la reserva.</summary>
[Route("api/interna/cirugias/{folioCirugia}/sangre")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.PedirSangre)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class SangreController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Estado de la cirugía, si tiene reserva de sangre y sus pedidos urgentes.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<SangreCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarSangreQuery(folioCirugia), cancelacion), TiposRespuesta.SangreCirugia);

    /// <summary>
    /// QX-11.1 y QX-11.2: pide sangre urgente sobre la reserva de la cirugía (ENV-008). Responde
    /// 400 si el componente no es del catálogo o las unidades no van de 1 a 20; 409 si la cirugía no
    /// está en preparación o en curso, o no tiene reserva; 503 si Banco de Sangre no lo recibe.
    /// </summary>
    [HttpPost("adicionales")]
    [ProducesResponseType<DataResponse<PedidoSangreResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Pedir(
        string folioCirugia, [FromBody] DataRequest<PedirSangreRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new PedirSangreCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.PedidoSangre,
            StatusCodes.Status201Created);
}
