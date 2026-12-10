using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.PedirEstudioImagen;
using Quirofano.Api.Presenters.Queries.ConfirmarEstudioImagen;
using Quirofano.Api.Presenters.Queries.ConsultarEstudiosImagen;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Estudios de imagen durante la cirugía (QX-12): el cirujano los pide a Imagenología y confirma que los recibió.</summary>
[Route("api/interna/cirugias/{folioCirugia}/estudios-imagen")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.PedirEstudiosImagen)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class EstudiosImagenController(ISender sender) : ControladorBase(sender)
{
    /// <summary>La cirugía, sus cirujanos y los estudios de imagen que se le han pedido.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<EstudiosImagenCirugiaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarEstudiosImagenQuery(folioCirugia), cancelacion), TiposRespuesta.EstudiosImagenCirugia);

    /// <summary>
    /// QX-12.1: pide a Imagenología una fluoroscopía o una radiografía portátil (ENV-016). Responde
    /// 400 si faltan datos o el cirujano no es del equipo; 409 si la cirugía no está en preparación
    /// o en curso; 503 si Imagenología no lo recibe, y entonces no se guarda.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DataResponse<EstudioImagenResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Pedir(
        string folioCirugia, [FromBody] DataRequest<PedirEstudioImagenRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new PedirEstudioImagenCommand(folioCirugia, peticion.Data.Attributes, User.Identity!.Name!), cancelacion),
            TiposRespuesta.EstudioImagen,
            StatusCodes.Status201Created);

    /// <summary>
    /// QX-12.2: lo que Imagenología tiene del estudio (ENV-017): si lo recibió, qué estudio tiene, su
    /// estado y si coincide con lo pedido. 404 si el folio no se pidió para la cirugía; 503 si
    /// Imagenología no responde.
    /// </summary>
    [HttpGet("{folioImagenologia}")]
    [ProducesResponseType<DataResponse<ConfirmacionEstudioImagenResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Confirmar(string folioCirugia, string folioImagenologia, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ConfirmarEstudioImagenQuery(folioCirugia, folioImagenologia), cancelacion),
            TiposRespuesta.ConfirmacionEstudioImagen);
}
