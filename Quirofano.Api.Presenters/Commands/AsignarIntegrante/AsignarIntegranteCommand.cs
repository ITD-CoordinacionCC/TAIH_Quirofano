using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarIntegrante;

/// <summary>QX-05.1 a QX-05.5: asignar una persona del personal, con su rol, al equipo de una cirugía.</summary>
public sealed record AsignarIntegranteCommand(string FolioCirugia, AsignarIntegranteRequest Datos)
    : IRequest<Resultado<IntegranteEquipoResponse>>;
