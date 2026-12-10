using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.AsignarIntegrante;
using Quirofano.Api.Presenters.Queries.ConsultarEquipo;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>El jefe de quirófano asigna el equipo quirúrgico de cada cirugía (QX-05).</summary>
[Route("api/interna/cirugias/{folioCirugia}/equipo")]
[Authorize(Policy = Politicas.AsignarEquipo)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class EquipoQuirurgicoController(ISender sender) : ControladorBase(sender)
{
    /// <summary>El equipo asignado, en el orden en que se asignó.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<IntegranteEquipoResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarEquipoQuery(folioCirugia), cancelacion), TiposRespuesta.EquipoQuirurgico);

    /// <summary>
    /// QX-05.1 a QX-05.5: asigna a la persona con su rol. Responde 400 si el rol no existe, 404 si
    /// Trabajo Social no la conoce, 409 si está inactiva, ya tiene ese rol en la cirugía o está en
    /// otra cirugía a la misma hora, y 503 si Trabajo Social no responde.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<IntegranteEquipoResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Asignar(
        string folioCirugia, [FromBody] DataRequest<AsignarIntegranteRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new AsignarIntegranteCommand(folioCirugia, peticion.Data.Attributes), cancelacion),
            TiposRespuesta.IntegranteEquipo,
            StatusCodes.Status201Created);
}
