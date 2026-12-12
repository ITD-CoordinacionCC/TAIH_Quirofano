using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RecibirSolicitud;
using Quirofano.Api.Presenters.Queries.ConsultarEstadoSolicitud;

namespace Quirofano.Api.Controllers.Externa;

/// <summary>REC-001: solicitudes de cirugía de Consulta Externa, Urgencias y Piso.</summary>
[Route("api/externa/v1/solicitudes-cirugia")]
[Authorize(Policy = Politicas.EnviarSolicitudes)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.ExternaV1)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class SolicitudesCirugiaV1Controller(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-02.1 a QX-02.4: recibe una solicitud; queda como SOLICITADA. Responde 201, o 200 si es
    /// un reenvío con el mismo claveOrigen (REC-005). avisos indica con qué solicitudes del
    /// paciente se empalma (QX-02.2).
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<SolicitudRecibidaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<DataResponse<SolicitudRecibidaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Recibir(
        [FromBody] DataRequest<RecibirSolicitudRequest> peticion, CancellationToken cancelacion)
    {
        var resultado = await Sender.Send(
            new RecibirSolicitudCommand(User.ModuloEntre(Solicitudes.ModulosOrigen), peticion.Data.Attributes), cancelacion);
        var status = resultado.Valor is { EsNueva: false } ? StatusCodes.Status200OK : StatusCodes.Status201Created;
        return Responder(resultado, TiposRespuesta.SolicitudCirugia, status);
    }

    /// <summary>
    /// QX-03.1: el módulo de origen consulta el estado de su solicitud y, si ya se programó, la
    /// sala y el horario de la cirugía. Cada módulo solo ve sus propias solicitudes.
    /// </summary>
    [HttpGet("{folioSolicitud}")]
    [ProducesResponseType<DataResponse<EstadoSolicitudResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Consultar(string folioSolicitud, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ConsultarEstadoSolicitudQuery(folioSolicitud, User.ModuloEntre(Solicitudes.ModulosOrigen)), cancelacion),
            TiposRespuesta.SolicitudCirugia);
}
