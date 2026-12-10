using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEstadoSolicitud;

/// <summary>
/// QX-03.1: el módulo de origen consulta su solicitud y, si ya se programó, su cirugía (REC-001).
/// </summary>
/// <param name="ModuloCuenta">El claim modulo del token: cada módulo solo ve sus propias solicitudes.</param>
public sealed record ConsultarEstadoSolicitudQuery(string FolioSolicitud, string? ModuloCuenta)
    : IRequest<Resultado<EstadoSolicitudResponse>>;
