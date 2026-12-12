using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarNota;

/// <summary>QX-09.1: el cirujano registra la nota postoperatoria y se envía a Expediente.</summary>
/// <param name="Usuario">El personalUuid de quien registra.</param>
public sealed record RegistrarNotaCommand(string FolioCirugia, RegistrarNotaRequest Datos, string Usuario)
    : IRequest<Resultado<NotaPostoperatoriaResponse>>;
