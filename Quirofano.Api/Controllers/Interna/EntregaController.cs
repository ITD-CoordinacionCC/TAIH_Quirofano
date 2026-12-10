using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.EntregarPaciente;
using Quirofano.Api.Presenters.Queries.ConsultarEntrega;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Entrega del paciente a Piso para su recuperación (QX-13): la hace la circulante al terminar la cirugía.</summary>
[Route("api/interna/cirugias/{folioCirugia}/entrega")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.EntregarPaciente)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class EntregaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Estado de la cirugía, las circulantes de su equipo y, si ya se entregó, la entrega.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<EntregaCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarEntregaQuery(folioCirugia), cancelacion), TiposRespuesta.EntregaRecuperacion);

    /// <summary>
    /// QX-13.1: entrega al paciente de una cirugía terminada a Piso (ENV-015) y guarda el folio del
    /// ingreso. Responde 400 si faltan datos o quien entrega no es circulante del equipo; 409 si la
    /// cirugía no está terminada, ya se entregó o Piso no tiene o rechazó la reserva de cama; 503
    /// si Piso no responde, sin guardar nada.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<EntregaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Entregar(
        string folioCirugia, [FromBody] DataRequest<EntregarPacienteRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new EntregarPacienteCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.EntregaRecuperacion,
            StatusCodes.Status201Created);
}
