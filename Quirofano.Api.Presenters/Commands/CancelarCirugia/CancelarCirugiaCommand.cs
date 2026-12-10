using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.CancelarCirugia;

/// <summary>QX-04.3: el jefe cancela una cirugía con un motivo del catálogo; Banco de Sangre libera la reserva.</summary>
public sealed record CancelarCirugiaCommand(string FolioCirugia, MotivoRequest Datos) : IRequest<Resultado<ProgramacionCirugiaResponse>>;
