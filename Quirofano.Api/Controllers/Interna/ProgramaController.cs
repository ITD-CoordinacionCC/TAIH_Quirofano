using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ConsultarPrograma;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Programa quirúrgico del día (QX-19), para todo el personal del área.</summary>
[Route("api/interna/programa")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class ProgramaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-19.1: las cirugías del día (yyyy-MM-dd; sin fecha, las de hoy), de la sala y el estado si
    /// se piden. 400 si la fecha, la sala o el estado no son válidos.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<ProgramaQuirurgicoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Consultar(
        [FromQuery] string? fecha, [FromQuery] string? claveSala, [FromQuery] string? estado, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarProgramaQuery(fecha, claveSala, estado), cancelacion), TiposRespuesta.ProgramaQuirurgico);
}
