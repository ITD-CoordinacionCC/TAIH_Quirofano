using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.ProgramarCirugia;
using Quirofano.Api.Presenters.Commands.RechazarSolicitud;
using Quirofano.Api.Presenters.Queries.ConsultarSolicitudesPendientes;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>
/// El jefe de quirófano o el cirujano revisan las solicitudes pendientes y las rechazan (QX-02.5);
/// el cirujano las programa (QX-03).
/// </summary>
[Route("api/interna/solicitudes-cirugia")]
[Authorize(Policy = Politicas.GestionarSolicitudes)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class SolicitudesCirugiaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Solicitudes SOLICITADAS, de la más antigua a la más reciente, con la duración estándar de su procedimiento.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<SolicitudResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarPendientes(CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarSolicitudesPendientesQuery(), cancelacion), TiposRespuesta.SolicitudesCirugia);

    /// <summary>QX-02.5: rechaza una solicitud pendiente con su motivo; queda como RECHAZADA.</summary>
    [HttpPost("{folioSolicitud}/rechazo")]
    [ProducesResponseType<DataResponse<SolicitudResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rechazar(
        string folioSolicitud, [FromBody] DataRequest<RechazarSolicitudRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RechazarSolicitudCommand(folioSolicitud, peticion.Data.Attributes.Motivo), cancelacion),
            TiposRespuesta.SolicitudCirugia);

    /// <summary>
    /// QX-03.1 a QX-03.6: programa la solicitud en una sala desde inicioProgramado (hora local);
    /// el fin sale de la duración estándar. Pide la sangre a Banco de Sangre si hace falta y la
    /// cama a Piso. Responde 409 si la sala ya está ocupada o la solicitud ya no está pendiente, y
    /// 503 si Banco de Sangre o Piso no responden.
    /// </summary>
    [HttpPost("{folioSolicitud}/programacion")]
    [Authorize(Policy = Politicas.ProgramarCirugias)]
    [ProducesResponseType<DataResponse<CirugiaProgramadaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Programar(
        string folioSolicitud, [FromBody] DataRequest<ProgramarCirugiaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ProgramarCirugiaCommand(folioSolicitud, peticion.Data.Attributes), cancelacion),
            TiposRespuesta.Cirugia,
            StatusCodes.Status201Created);
}
