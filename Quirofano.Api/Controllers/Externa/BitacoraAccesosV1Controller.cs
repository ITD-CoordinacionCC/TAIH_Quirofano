using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ConsultarAccesos;

namespace Quirofano.Api.Controllers.Externa;

/// <summary>REC-003: la bitácora de accesos a la API, para la cuenta de servicio de Seguridad Informática.</summary>
[Route("api/externa/v1/bitacora-accesos")]
[Authorize(Policy = Politicas.ConsultarAccesos)]
[ApiExplorerSettings(GroupName = DocumentosSwagger.ExternaV1)]
[Produces("application/json")]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErroresResponse>(StatusCodes.Status403Forbidden)]
public sealed class BitacoraAccesosV1Controller(ISender sender) : ControladorBase(sender)
{
    /// <summary>
    /// Las peticiones que recibió la API entre desde y hasta (yyyy-MM-ddTHH:mm:ss, hora local,
    /// incluidas), aceptadas o rechazadas: fecha, usuario, rol, método, ruta, código de respuesta e
    /// IP. usuario y rol van en null si la petición no traía un token válido. 400 si falta una
    /// fecha, no es válida o desde es posterior a hasta.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<DataResponse<List<AccesoResponse>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Consultar([FromQuery] string? desde, [FromQuery] string? hasta, CancellationToken cancelacion) =>
        Responder(await Sender.Send(new ConsultarAccesosQuery(desde, hasta), cancelacion), TiposRespuesta.Accesos);
}
