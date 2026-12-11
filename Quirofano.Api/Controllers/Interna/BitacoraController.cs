using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.RegistrarAccionBitacora;
using Quirofano.Api.Presenters.Queries.ConsultarBitacora;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>Bitácora de acciones del quirófano (QX-15): limpiezas, esterilización y equipo.</summary>
[Route("api/interna/bitacora")]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Authorize(Policy = Politicas.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class BitacoraController(ISender sender) : ControladorBase(sender)
{
    /// <summary>QX-15.6: las acciones de un día (yyyy-MM-dd; sin fecha, hoy), por sala, equipo (inventario o clave de artículo) o tipo.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<BitacoraResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(
        [FromQuery] string? fecha, [FromQuery] string? claveSala, [FromQuery] string? equipo, [FromQuery] string? tipo,
        CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarBitacoraQuery(fecha, claveSala, equipo, tipo), cancelacion), TiposRespuesta.Bitacora);

    /// <summary>
    /// QX-15.1: registra la acción con el usuario como responsable y la hora actual, y cambia el
    /// estado de la sala o el equipo (QX-15.4). Limpieza registra las limpiezas, enfermería la
    /// esterilización y el jefe todas (403 si el rol no la registra). 400 si faltan datos o el
    /// artículo no es del tipo que pide; 404 si la sala o el artículo no existen; 409 si la sala está
    /// en uso (QX-15.5) o su estado o el del equipo no admiten la acción; 503 si Almacén no responde.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Politicas.RegistrarBitacora)]
    [ProducesResponseType<DataResponse<AccionBitacoraResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar([FromBody] DataRequest<RegistrarAccionBitacoraRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(
                new RegistrarAccionBitacoraCommand(peticion.Data.Attributes, User.Identity!.Name!, User.FindFirst(Claims.Rol)!.Value), cancelacion),
            TiposRespuesta.AccionBitacora,
            StatusCodes.Status201Created);
}
