using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ObtenerToken;

public sealed record ObtenerTokenQuery(string? ClientId, string? ClientSecret)
    : IRequest<Resultado<TokenResponse>>;
