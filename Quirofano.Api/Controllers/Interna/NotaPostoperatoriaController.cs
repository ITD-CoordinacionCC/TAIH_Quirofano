using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarNota;
using Quirofano.Api.Presenters.Queries.ConsultarNota;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Nota postoperatoria (QX-09): la registra el cirujano y va a Expediente.</summary>
[Route("api/interna/cirugias/{folioCirugia}/nota-postoperatoria")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.RegistrarNotaPostoperatoria)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class NotaPostoperatoriaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Estado de la cirugía, sus cirujanos, las cuentas del conteo y, si ya se registró, la nota.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<NotaCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarNotaQuery(folioCirugia), cancelacion), TiposRespuesta.NotaPostoperatoria);

    /// <summary>
    /// QX-09.1 a QX-09.3: registra la nota de una cirugía terminada y la envía a Expediente
    /// (ENV-002). Responde 400 con un error NOTA_INCOMPLETA por cada dato que falta, para que el
    /// cirujano lo complete; 409 si la cirugía no está terminada o ya tiene su nota; 503 si
    /// Expediente no responde, sin guardar nada.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<NotaPostoperatoriaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar(
        string folioCirugia, [FromBody] DataRequest<RegistrarNotaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RegistrarNotaCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.NotaPostoperatoria,
            StatusCodes.Status201Created);
}
