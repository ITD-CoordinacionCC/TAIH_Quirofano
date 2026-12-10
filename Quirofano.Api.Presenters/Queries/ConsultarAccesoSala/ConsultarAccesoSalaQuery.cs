using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAccesoSala;

/// <summary>
/// QX-01.6 y QX-01.7: autorizar el acceso a una sala solo al personal asignado a la cirugía que
/// se hace en ella.
/// </summary>
public sealed record ConsultarAccesoSalaQuery(string ClaveSala, Guid PersonalUuid) : IRequest<Resultado<AccesoSalaResponse>>;
