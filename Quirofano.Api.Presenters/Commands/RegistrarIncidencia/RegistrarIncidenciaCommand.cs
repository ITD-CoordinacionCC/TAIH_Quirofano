using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarIncidencia;

/// <summary>QX-14.1: alguien del equipo quirúrgico registra una incidencia de la cirugía.</summary>
/// <param name="Usuario">El client_id de quien registra (el sub del token).</param>
public sealed record RegistrarIncidenciaCommand(string FolioCirugia, RegistrarIncidenciaRequest Datos, string Usuario)
    : IRequest<Resultado<IncidenciaResponse>>;
