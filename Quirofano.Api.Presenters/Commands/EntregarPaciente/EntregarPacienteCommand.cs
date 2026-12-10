using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.EntregarPaciente;

/// <summary>QX-13.1: la circulante entrega al paciente de una cirugía terminada a Piso para su recuperación.</summary>
/// <param name="Usuario">El client_id de quien registra (el sub del token).</param>
public sealed record EntregarPacienteCommand(string FolioCirugia, EntregarPacienteRequest Datos, string Usuario)
    : IRequest<Resultado<EntregaResponse>>;
