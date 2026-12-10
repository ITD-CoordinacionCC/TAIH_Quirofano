using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.TerminarCirugia;

/// <summary>
/// QX-07.6: terminar la cirugía solo con la salida registrada y la cuenta de gasas e instrumental
/// correcta. QX-13.1 agrega aquí la entrega del paciente a Piso.
/// </summary>
public sealed record TerminarCirugiaCommand(string FolioCirugia) : IRequest<Resultado<CirugiaTerminadaResponse>>;
