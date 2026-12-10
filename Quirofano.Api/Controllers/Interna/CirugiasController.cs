using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarConteo;
using Quirofano.Api.Presenters.Commands.RegistrarFase;
using Quirofano.Api.Presenters.Commands.TerminarCirugia;
using Quirofano.Api.Presenters.Queries.ConsultarCirugiaSegura;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>La circulante (enfermería quirúrgica) aplica la lista de cirugía segura y termina la cirugía (QX-07).</summary>
[Route("api/interna/cirugias")]
[Authorize(Policy = Politicas.AplicarCirugiaSegura)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class CirugiasController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Las tres fases con sus puntos, cuáles ya están registradas, la siguiente y el conteo.</summary>
    [HttpGet("{folioCirugia}/cirugia-segura")]
    [ProducesResponseType<DataResponse<CirugiaSeguraResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarCirugiaSegura(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarCirugiaSeguraQuery(folioCirugia), cancelacion), TiposRespuesta.CirugiaSegura);

    /// <summary>
    /// QX-07.1 a QX-07.4: registra ENTRADA, PAUSA_QUIRURGICA o SALIDA con todos sus puntos
    /// confirmados, en orden y una sola vez. La entrada y la pausa se registran con la cirugía en
    /// preparación; la pausa la pasa a en curso; la salida se registra en curso.
    /// </summary>
    [HttpPost("{folioCirugia}/cirugia-segura/{fase}")]
    [ProducesResponseType<DataResponse<FaseRegistradaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarFase(
        string folioCirugia, string fase, [FromBody] DataRequest<RegistrarFaseRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(
                new RegistrarFaseCommand(folioCirugia, fase, peticion.Data.Attributes.PuntosConfirmados, User.Identity!.Name!),
                cancelacion),
            TiposRespuesta.FaseCirugiaSegura,
            StatusCodes.Status201Created);

    /// <summary>QX-07.5: registra el conteo de gasas e instrumental de una cirugía en curso; un recuento reemplaza al anterior.</summary>
    [HttpPut("{folioCirugia}/conteo")]
    [ProducesResponseType<DataResponse<ConteoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarConteo(
        string folioCirugia, [FromBody] DataRequest<RegistrarConteoRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new RegistrarConteoCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.ConteoQuirurgico);

    /// <summary>QX-07.6: termina la cirugía en curso si la salida está registrada y la cuenta de gasas e instrumental es correcta.</summary>
    [HttpPost("{folioCirugia}/terminacion")]
    [ProducesResponseType<DataResponse<CirugiaTerminadaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Terminar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new TerminarCirugiaCommand(folioCirugia), cancelacion), TiposRespuesta.Cirugia);
}
