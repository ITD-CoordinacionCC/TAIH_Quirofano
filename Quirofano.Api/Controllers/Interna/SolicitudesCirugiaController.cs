using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RechazarSolicitud;
using Quirofano.Api.Presenters.Queries.ConsultarSolicitudesPendientes;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>QX-02.5: el jefe de quirófano o el cirujano revisan las solicitudes pendientes y las rechazan.</summary>
[Route("api/interna/solicitudes-cirugia")]
[Authorize(Policy = Politicas.GestionarSolicitudes)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class SolicitudesCirugiaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Solicitudes SOLICITADAS, de la más antigua a la más reciente.</summary>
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
}
