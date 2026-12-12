using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.AsignarEncargado;
using Quirofano.Api.Presenters.Commands.RegistrarVerificacion;
using Quirofano.Api.Presenters.Queries.ConsultarVerificacion;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>
/// Verificación preoperatoria (QX-06): el jefe asigna al encargado y el encargado, de enfermería o
/// de anestesiología, la registra.
/// </summary>
[Route("api/interna/cirugias/{folioCirugia}/verificacion")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
public sealed class VerificacionPreoperatoriaController(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// QX-06.2 a QX-06.4: encargado, puntos por contestar, lo que responden Trabajo Social,
    /// Expediente y Banco de Sangre (mientras la cirugía está programada) y la última verificación.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = Politicas.ConsultarVerificacion)]
    [ProducesResponseType<DataResponse<VerificacionPreoperatoriaResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(string folioCirugia, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarVerificacionQuery(folioCirugia), cancelacion), TiposRespuesta.VerificacionPreoperatoria);

    /// <summary>QX-06.1: asigna como encargado a una cuenta activa de enfermería o de anestesiología; reemplaza al anterior.</summary>
    [HttpPut("encargado")]
    [Authorize(Policy = Politicas.AsignarEquipo)]
    [ProducesResponseType<DataResponse<EncargadoVerificacionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AsignarEncargado(
        string folioCirugia, [FromBody] DataRequest<AsignarEncargadoRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new AsignarEncargadoCommand(folioCirugia, peticion.Data.Attributes.PersonalUuid), cancelacion),
            TiposRespuesta.EncargadoVerificacion);

    /// <summary>
    /// QX-06.5 a QX-06.9: el encargado registra la verificación con todos sus puntos. Apta deja la
    /// cirugía en preparación; no apta la suspende con su motivo; no verificada (otro módulo no
    /// respondió) la deja programada. Responde 400 si faltan puntos, 403 si no es el encargado y
    /// 409 si la cirugía no está programada o no tiene encargado.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Politicas.RealizarVerificacion)]
    [ProducesResponseType<DataResponse<VerificacionResultadoResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(
        string folioCirugia, [FromBody] DataRequest<RegistrarVerificacionRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(
                new RegistrarVerificacionCommand(folioCirugia, peticion.Data.Attributes.Respuestas, User.PersonalUuid()), cancelacion),
            TiposRespuesta.VerificacionPreoperatoria,
            StatusCodes.Status201Created);
}
