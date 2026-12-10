using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.SuspenderCirugia;

/// <summary>QX-04.2: el jefe suspende una cirugía con un motivo del catálogo; Banco de Sangre libera la reserva.</summary>
public sealed record SuspenderCirugiaCommand(string FolioCirugia, MotivoRequest Datos) : IRequest<Resultado<ProgramacionCirugiaResponse>>;
