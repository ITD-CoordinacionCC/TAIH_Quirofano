using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSangre;

/// <summary>QX-11: estado de la cirugía, si tiene reserva de sangre y sus pedidos urgentes.</summary>
public sealed record ConsultarSangreQuery(string FolioCirugia) : IRequest<Resultado<SangreCirugiaResponse>>;
