using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEntrega;

/// <summary>QX-13.1: estado de la cirugía, sus circulantes y, si ya se entregó, la entrega.</summary>
public sealed record ConsultarEntregaQuery(string FolioCirugia) : IRequest<Resultado<EntregaCirugiaResponse>>;
