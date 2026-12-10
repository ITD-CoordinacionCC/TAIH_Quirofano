using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarConsumos;

/// <summary>QX-10: la cirugía, sus circulantes y los consumos registrados.</summary>
public sealed record ConsultarConsumosQuery(string FolioCirugia) : IRequest<Resultado<ConsumosCirugiaResponse>>;
