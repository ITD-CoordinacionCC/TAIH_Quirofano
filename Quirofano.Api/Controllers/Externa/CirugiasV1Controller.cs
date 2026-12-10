using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ConsultarPrograma;

namespace Quirofano.Api.Controllers.Externa;

/// <summary>REC-002, REC-004 y REC-006: el programa del día para Farmacia, Almacén y Trabajo Social.</summary>
[Route("api/externa/v1/cirugias")]
[Authorize(Policy = Politicas.ConsultarPrograma)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.ExternaV1)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class CirugiasV1Controller(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-19.1: las cirugías que empiezan en la fecha (yyyy-MM-dd), en el orden del programa, con
    /// su estado: una suspendida o cancelada aparece así, y una reprogramada, en su nueva fecha. 400
    /// si la fecha falta o no es válida.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<CirugiaProgramaV1Response>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Consultar([FromQuery] string? fecha, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarProgramaV1Query(fecha), cancelacion), TiposRespuesta.Cirugias);
}
