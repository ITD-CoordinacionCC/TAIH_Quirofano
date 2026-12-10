using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarCirugiaSegura;

/// <summary>QX-07: las fases de la cirugía con sus puntos, cuáles ya están registradas y el conteo.</summary>
public sealed record ConsultarCirugiaSeguraQuery(string FolioCirugia) : IRequest<Resultado<CirugiaSeguraResponse>>;
