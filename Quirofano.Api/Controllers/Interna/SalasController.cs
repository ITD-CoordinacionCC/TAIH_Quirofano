using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands.CambiarEstadoSala;
using Quirofano.Api.Presenters.Commands.RegistrarSala;
using Quirofano.Api.Presenters.Queries.ConsultarAccesoSala;
using Quirofano.Api.Presenters.Queries.ConsultarSalas;

namespace Quirofano.Api.Controllers.Interna;

/// <summary>QX-01: administrar las salas quirúrgicas.</summary>
[Route("api/interna/salas")]
[Authorize(Policy = Politicas.Interna)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.Interna)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class SalasController(ISender sender) : ControladorBase(sender)
{
    /// <summary>QX-01.4: consulta las salas con su tipo y estado. Todos los roles.</summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<SalaResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarSalasQuery(), cancelacion), TiposRespuesta.Salas);

    /// <summary>QX-01.1 a QX-01.3: registra una sala. Jefe, cirujano o anestesiólogo.</summary>
    [HttpPost]
    [Authorize(Policy = Politicas.AdministrarSalas)]
    [ProducesResponseType<DataResponse<SalaResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(
        [FromBody] DataRequest<RegistrarSalaRequest> peticion, CancellationToken cancelacion)
    {
        var sala = peticion.Data.Attributes;
        return Responder(
            await Sender.Send(new RegistrarSalaCommand(sala.ClaveSala, sala.Nombre, sala.Tipo, sala.Estado), cancelacion),
            TiposRespuesta.Sala,
            StatusCodes.Status201Created);
    }

    /// <summary>QX-01.5: cambia el estado de una sala. Jefe, cirujano o anestesiólogo.</summary>
    [HttpPatch("{claveSala}/estado")]
    [Authorize(Policy = Politicas.AdministrarSalas)]
    [ProducesResponseType<DataResponse<SalaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        string claveSala, [FromBody] DataRequest<CambiarEstadoSalaRequest> peticion, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new CambiarEstadoSalaCommand(claveSala, peticion.Data.Attributes.Estado), cancelacion),
            TiposRespuesta.Sala);

    /// <summary>
    /// QX-01.6 y QX-01.7: autoriza el acceso a la sala solo si la persona está asignada a la
    /// cirugía que se hace en ella (en preparación o en curso). Todos los roles.
    /// </summary>
    [HttpGet("{claveSala}/accesos/{personalUuid:guid}")]
    [ProducesResponseType<DataResponse<AccesoSalaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConsultarAcceso(string claveSala, Guid personalUuid, CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ConsultarAccesoSalaQuery(claveSala, personalUuid), cancelacion),
            TiposRespuesta.AccesoSala);
}
