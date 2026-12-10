using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarProgramacionCirugia;

/// <summary>QX-04: la sala, el horario, el estado y el último movimiento de la cirugía.</summary>
public sealed record ConsultarProgramacionCirugiaQuery(string FolioCirugia) : IRequest<Resultado<ProgramacionCirugiaResponse>>;
