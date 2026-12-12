using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarEncargado;

/// <summary>QX-06.1: el jefe elige al encargado de la verificación entre los integrantes del equipo.</summary>
public sealed record AsignarEncargadoCommand(string FolioCirugia, string? PersonalUuid) : IRequest<Resultado<EncargadoVerificacionResponse>>;
