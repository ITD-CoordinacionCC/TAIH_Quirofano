using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.ReprogramarCirugia;

/// <summary>QX-04.1: el jefe cambia la sala o el horario de una cirugía programada, con su motivo.</summary>
public sealed record ReprogramarCirugiaCommand(string FolioCirugia, ReprogramarCirugiaRequest Datos)
    : IRequest<Resultado<ProgramacionCirugiaResponse>>;
