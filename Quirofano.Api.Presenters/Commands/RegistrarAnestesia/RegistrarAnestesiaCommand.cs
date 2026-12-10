using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarAnestesia;

/// <summary>QX-08.1: el anestesiólogo registra la anestesia y la nota anestésica se envía a Expediente.</summary>
/// <param name="Usuario">El client_id de quien registra (el sub del token).</param>
public sealed record RegistrarAnestesiaCommand(string FolioCirugia, RegistrarAnestesiaRequest Datos, string Usuario)
    : IRequest<Resultado<RegistroAnestesicoResponse>>;
