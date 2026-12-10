using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ConsultarProcedimientos;

namespace Quirofano.Api.Controllers.Externa;

/// <summary>REC-001: catálogo de procedimientos para los módulos que mandan solicitudes.</summary>
[Route("api/externa/v1/procedimientos")]
[Authorize(Policy = Politicas.EnviarSolicitudes)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.ExternaV1)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class ProcedimientosV1Controller(ISender sender) : ControladorBase(sender)
{
    /// <summary>QX-03.2: procedimientos con la duración estándar que definió Quirófano.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<ProcedimientoResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarProcedimientosQuery(), cancelacion), TiposRespuesta.Procedimientos);
}
