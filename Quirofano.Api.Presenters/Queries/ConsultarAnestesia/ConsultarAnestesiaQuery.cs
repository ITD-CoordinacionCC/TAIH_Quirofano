using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAnestesia;

/// <summary>QX-08.1: estado de la cirugía, sus anestesiólogos y, si ya se registró, la anestesia.</summary>
public sealed record ConsultarAnestesiaQuery(string FolioCirugia) : IRequest<Resultado<AnestesiaCirugiaResponse>>;
