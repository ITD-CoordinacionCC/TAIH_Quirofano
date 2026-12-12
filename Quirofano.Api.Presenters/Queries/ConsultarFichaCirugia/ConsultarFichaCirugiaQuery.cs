using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarFichaCirugia;

/// <summary>QX-19: el detalle de una cirugía del programa, por su folio.</summary>
public sealed record ConsultarFichaCirugiaQuery(string FolioCirugia) : IRequest<Resultado<FichaCirugiaResponse>>;
