using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSalas;

/// <summary>QX-01.4: consultar las salas con su tipo y estado.</summary>
public sealed record ConsultarSalasQuery : IRequest<Resultado<List<SalaResponse>>>;
