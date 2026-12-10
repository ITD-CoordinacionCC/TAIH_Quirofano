using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Queries.ObtenerToken;

namespace Quirofano.Api.Controllers;

[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(Politicas.LimiteToken)]
public sealed class AuthController(ISender sender) : ControladorBase(sender)
{
    /// <summary>Emite el token de un usuario del módulo o de una cuenta de servicio.</summary>
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType<DataResponse<TokenResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroresResponse>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Token(
        [FromForm(Name = "client_id")] string? clientId,
        [FromForm(Name = "client_secret")] string? clientSecret,
        CancellationToken cancelacion) =>
        Responder(
            await Sender.Send(new ObtenerTokenQuery(clientId, clientSecret), cancelacion),
            TiposRespuesta.Token);
}
