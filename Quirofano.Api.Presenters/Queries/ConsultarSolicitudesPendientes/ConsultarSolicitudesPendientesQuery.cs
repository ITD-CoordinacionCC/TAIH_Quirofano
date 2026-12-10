using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSolicitudesPendientes;

/// <summary>Solicitudes que esperan programarse o rechazarse: de aquí se elige la que se rechaza (QX-02.5).</summary>
public sealed record ConsultarSolicitudesPendientesQuery : IRequest<Resultado<List<SolicitudResponse>>>;
