using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarVerificacion;

/// <summary>QX-06.2 a QX-06.9: el encargado registra la verificación con todos sus puntos contestados.</summary>
/// <param name="Usuario">El client_id de quien registra (el sub del token).</param>
public sealed record RegistrarVerificacionCommand(string FolioCirugia, List<RespuestaPuntoRequest>? Respuestas, string Usuario)
    : IRequest<Resultado<VerificacionResultadoResponse>>;
