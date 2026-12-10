using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.CancelarCirugia;
using Quirofano.Api.Presenters.Commands.ReprogramarCirugia;
using Quirofano.Api.Presenters.Commands.SuspenderCirugia;
using Quirofano.Api.Presenters.Queries.ConsultarProgramacionCirugia;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Reprogramar, suspender o cancelar una cirugía (QX-04): lo hace el jefe de quirófano.</summary>
[Route("api/interna/cirugias/{folioCirugia}")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.ModificarProgramacion)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class ProgramacionCirugiaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Sala, horario, estado y último movimiento de la cirugía.</summary>
    [HttpGet("programacion")]
    [ProducesResponseType<DataResponse<ProgramacionCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarProgramacionCirugiaQuery(folioCirugia), cancelacion), TiposRespuesta.ProgramacionCirugia);

    /// <summary>
    /// QX-04.1: cambia la sala o el horario de una cirugía programada; conserva su duración. El
    /// módulo de origen ve el cambio como ultimoMovimiento (REC-001). Responde 400 si el motivo no
    /// es del catálogo o el horario ya pasó; 409 si la cirugía no está programada o la sala está
    /// ocupada en ese horario.
    /// </summary>
    [HttpPost("reprogramacion")]
    [ProducesResponseType<DataResponse<ProgramacionCirugiaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reprogramar(
        string folioCirugia, [FromBody] DataRequest<ReprogramarCirugiaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ReprogramarCirugiaCommand(folioCirugia, peticion.Data.Attributes), cancelacion),
            TiposRespuesta.ProgramacionCirugia);

    /// <summary>
    /// QX-04.2 y QX-04.4: suspende una cirugía programada o en preparación con un motivo del
    /// catálogo; Banco de Sangre libera la reserva (ENV-007). Responde 503 si Banco de Sangre no lo
    /// confirma, sin cambiar nada.
    /// </summary>
    [HttpPost("suspension")]
    [ProducesResponseType<DataResponse<ProgramacionCirugiaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Suspender(
        string folioCirugia, [FromBody] DataRequest<MotivoRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new SuspenderCirugiaCommand(folioCirugia, peticion.Data.Attributes), cancelacion),
            TiposRespuesta.ProgramacionCirugia);

    /// <summary>
    /// QX-04.3 y QX-04.4: cancela una cirugía programada, en preparación o suspendida con un motivo
    /// del catálogo; la solicitud queda CANCELADA y Banco de Sangre libera la reserva (ENV-007).
    /// Responde 503 si Banco de Sangre no lo confirma, sin cambiar nada.
    /// </summary>
    [HttpPost("cancelacion")]
    [ProducesResponseType<DataResponse<ProgramacionCirugiaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Cancelar(
        string folioCirugia, [FromBody] DataRequest<MotivoRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new CancelarCirugiaCommand(folioCirugia, peticion.Data.Attributes), cancelacion),
            TiposRespuesta.ProgramacionCirugia);
}
