using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarConteo;

/// <summary>QX-07.5: registrar el conteo de gasas e instrumental, con el instrumental que no se utilizó.</summary>
public sealed record RegistrarConteoCommand(string FolioCirugia, RegistrarConteoRequest Datos, string Responsable)
    : IRequest<Resultado<ConteoResponse>>;
