using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEquipo;

/// <summary>QX-05: el equipo quirúrgico asignado a la cirugía.</summary>
public sealed record ConsultarEquipoQuery(string FolioCirugia) : IRequest<Resultado<List<IntegranteEquipoResponse>>>;
