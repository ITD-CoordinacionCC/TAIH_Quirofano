using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarEncargado;

/// <summary>QX-06.1: el jefe asigna como encargado de la verificación a una cuenta de enfermería o de anestesiología.</summary>
public sealed record AsignarEncargadoCommand(string FolioCirugia, string? Usuario) : IRequest<Resultado<EncargadoVerificacionResponse>>;
