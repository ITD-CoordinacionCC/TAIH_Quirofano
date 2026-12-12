using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api;

/// <summary>
/// Arma el cuerpo de error. Por defecto usa el formato de CONTRATO-HOSPITAL v0.2, con el title
/// estándar del código HTTP. Si el token trae un claim modulo de FormatoErroresAnterior, usa el
/// formato que ese módulo acordó: { "errors": [ "texto" ] }. También lo usa el programa del día
/// consultado sin token (<see cref="ProgramaSinToken"/>), porque quienes lo consultan acordaron ese.
/// </summary>
public static class RespuestasError
{
    /// <summary>Siempre en el formato nuevo: para el 401, que no trae módulo.</summary>
    public static ErroresResponse Crear(int status, string codigo, string detalle) =>
        Crear(status, [new ErrorResultado(codigo, detalle)]);

    public static object Crear(HttpContext contexto, int status, string codigo, string detalle) =>
        Crear(contexto, status, [new ErrorResultado(codigo, detalle)]);

    public static object Crear(HttpContext contexto, int status, List<ErrorResultado> errores) =>
        UsaFormatoAnterior(contexto)
            ? new ErroresAnteriorResponse(errores.ConvertAll(error => error.Detalle))
            : Crear(status, errores);

    private static ErroresResponse Crear(int status, List<ErrorResultado> errores) =>
        new(errores.ConvertAll(error =>
            new ErrorResponse(error.Codigo, ReasonPhrases.GetReasonPhrase(status), error.Detalle, status)));

    private static bool UsaFormatoAnterior(HttpContext contexto)
    {
        // Quien tiene acceso a Quirófano es usuario propio, aunque también traiga otros módulos.
        var modulos = contexto.RequestServices.GetRequiredService<IOptions<OpcionesFormatoErrores>>().Value.Modulos;
        var propio = contexto.User.ModuloEntre([ContratoSeguridad.ModuloPropio]) is not null;
        return (!propio && contexto.User.ModuloEntre(modulos) is not null) || ProgramaSinToken.Aplica(contexto);
    }
}
