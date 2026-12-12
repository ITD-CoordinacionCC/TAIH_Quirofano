using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ConsultarFichaCirugia;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Detalle de una cirugía del programa (QX-19), para todo el personal del área.</summary>
[Route("api/interna/cirugias/{folioCirugia}/ficha")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class FichaCirugiaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-19: sala, horario, estado, avance y folios de la cirugía, sin contenido clínico. 404 si
    /// el folio no existe.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<FichaCirugiaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarFichaCirugiaQuery(folioCirugia), cancelacion), TiposRespuesta.FichaCirugia);
}
