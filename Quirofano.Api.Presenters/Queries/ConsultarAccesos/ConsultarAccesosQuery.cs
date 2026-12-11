using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAccesos;

/// <summary>REC-003: las peticiones que recibió la API entre desde y hasta (yyyy-MM-ddTHH:mm:ss, hora local).</summary>
public sealed record ConsultarAccesosQuery(string? Desde, string? Hasta) : IRequest<Resultado<List<AccesoResponse>>>;
