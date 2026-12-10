using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarAnestesia;
using Quirofano.Api.Presenters.Queries.ConsultarAnestesia;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Registro anestésico (QX-08): lo hace el anestesiólogo y la nota anestésica va a Expediente.</summary>
[Route("api/interna/cirugias/{folioCirugia}/anestesia")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.RegistrarAnestesia)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class AnestesiaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Estado de la cirugía, los anestesiólogos de su equipo y, si ya se registró, la anestesia.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<AnestesiaCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarAnestesiaQuery(folioCirugia), cancelacion), TiposRespuesta.RegistroAnestesico);

    /// <summary>
    /// QX-08.1 a QX-08.3: registra la anestesia y envía la nota anestésica a Expediente (ENV-002).
    /// Responde 400 si el tipo no existe, el ASA está fuera de 1 a 6, falta la hora de inicio o el
    /// anestesiólogo no es del equipo; 409 si la cirugía no está en preparación, en curso o
    /// terminada, o ya tiene su registro; 503 si Expediente no responde, sin guardar nada.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<RegistroAnestesicoResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar(
        string folioCirugia, [FromBody] DataRequest<RegistrarAnestesiaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RegistrarAnestesiaCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.RegistroAnestesico,
            StatusCodes.Status201Created);
}
