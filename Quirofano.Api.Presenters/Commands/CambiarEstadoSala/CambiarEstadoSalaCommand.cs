using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.CambiarEstadoSala;

/// <summary>QX-01.5: cambiar el estado de una sala.</summary>
public sealed record CambiarEstadoSalaCommand(string ClaveSala, string? Estado) : IRequest<Resultado<SalaResponse>>;
