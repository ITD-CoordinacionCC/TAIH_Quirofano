using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarNota;

/// <summary>QX-09.1: estado de la cirugía, sus cirujanos, las cuentas del conteo y, si ya se registró, la nota.</summary>
public sealed record ConsultarNotaQuery(string FolioCirugia) : IRequest<Resultado<NotaCirugiaResponse>>;
