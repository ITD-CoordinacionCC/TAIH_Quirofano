using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarIncidencia;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Incidencias y eventos adversos de la cirugía (QX-14), que registra el equipo quirúrgico.</summary>
[Route("api/interna/cirugias/{folioCirugia}/incidencias")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.RegistrarIncidencias)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class IncidenciasController(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-14.1: documenta la incidencia en Expediente (ENV-002) y la guarda con el folio del
    /// documento. 400 sin descripción, con un tipo que no existe, datos que faltan o si quien la
    /// reporta no es del equipo (QX-14.2); 404 si la cirugía no existe; 503 si Expediente no la
    /// recibe, y entonces no se guarda.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<IncidenciaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar(
        string folioCirugia, [FromBody] DataRequest<RegistrarIncidenciaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RegistrarIncidenciaCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.Incidencia,
            StatusCodes.Status201Created);
}
