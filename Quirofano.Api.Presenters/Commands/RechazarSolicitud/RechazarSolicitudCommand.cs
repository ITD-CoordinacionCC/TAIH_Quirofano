using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RechazarSolicitud;

/// <summary>QX-02.5: rechazar una solicitud con su motivo; queda como rechazada.</summary>
public sealed record RechazarSolicitudCommand(string FolioSolicitud, string? Motivo) : IRequest<Resultado<SolicitudResponse>>;
