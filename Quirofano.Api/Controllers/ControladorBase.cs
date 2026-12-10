using MediatR;
using Microsoft.AspNetCore.Mvc;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Controllers;

/// <summary>Convierte el Resultado de un handler en la respuesta HTTP (sección 4).</summary>
[ApiController]
public abstract class ControladorBase(ISender sender) : ControllerBase
{
    private static readonly Dictionary<TipoFalla, int> CodigosPorFalla = new()
    {
        [TipoFalla.Validacion] = StatusCodes.Status400BadRequest,
        [TipoFalla.NoAutenticado] = StatusCodes.Status401Unauthorized,
        [TipoFalla.Prohibido] = StatusCodes.Status403Forbidden,
        [TipoFalla.NoEncontrado] = StatusCodes.Status404NotFound,
        [TipoFalla.Duplicado] = StatusCodes.Status409Conflict,
        [TipoFalla.Conflicto] = StatusCodes.Status409Conflict,
        [TipoFalla.ServicioExterno] = StatusCodes.Status503ServiceUnavailable,
    };

    protected ISender Sender { get; } = sender;

    protected IActionResult Responder<T>(Resultado<T> resultado, string tipo, int statusExito = StatusCodes.Status200OK)
    {
        if (resultado.EsExitoso)
        {
            return StatusCode(statusExito, new DataResponse<T>(new DatosResponse<T>(tipo, resultado.Valor!)));
        }

        var status = CodigosPorFalla[resultado.Falla!.Value];
        return StatusCode(status, RespuestasError.Crear(HttpContext, status, resultado.Errores));
    }
}
