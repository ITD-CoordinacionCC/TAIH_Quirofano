using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.ProgramarCirugia;

/// <summary>QX-03.1 a QX-03.6: programar una solicitud en una sala, a una fecha y hora.</summary>
public sealed record ProgramarCirugiaCommand(string FolioSolicitud, ProgramarCirugiaRequest Datos)
    : IRequest<Resultado<CirugiaProgramadaResponse>>;
