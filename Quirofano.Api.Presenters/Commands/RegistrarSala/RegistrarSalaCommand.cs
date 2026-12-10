using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarSala;

/// <summary>QX-01.1 a QX-01.3: registrar una sala quirúrgica.</summary>
public sealed record RegistrarSalaCommand(string? ClaveSala, string? Nombre, string? Tipo, string? Estado)
    : IRequest<Resultado<SalaResponse>>;
