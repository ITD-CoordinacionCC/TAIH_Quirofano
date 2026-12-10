using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEstudiosImagen;

/// <summary>QX-12: la cirugía, sus cirujanos y los estudios de imagen que se le han pedido.</summary>
public sealed record ConsultarEstudiosImagenQuery(string FolioCirugia) : IRequest<Resultado<EstudiosImagenCirugiaResponse>>;
