using Microsoft.AspNetCore.WebUtilities;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api;

/// <summary>Arma el cuerpo de error de CONTRATO-HOSPITAL v0.2 con el title estándar del código HTTP.</summary>
public static class RespuestasError
{
    public static ErroresResponse Crear(int status, string codigo, string detalle) =>
        Crear(status, [new ErrorResultado(codigo, detalle)]);

    public static ErroresResponse Crear(int status, List<ErrorResultado> errores) =>
        new(errores.ConvertAll(error =>
            new ErrorResponse(error.Codigo, ReasonPhrases.GetReasonPhrase(status), error.Detalle, status)));
}
