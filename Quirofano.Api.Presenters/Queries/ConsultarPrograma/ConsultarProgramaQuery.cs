using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarPrograma;

/// <summary>QX-19.1: las cirugías del día por sala y estado. Sin fecha, las de hoy.</summary>
public sealed record ConsultarProgramaQuery(string? Fecha, string? ClaveSala, string? Estado) : IRequest<Resultado<ProgramaQuirurgicoResponse>>;

/// <summary>REC-002, REC-004 y REC-006: el programa del día para Farmacia, Almacén y Trabajo Social; la fecha es obligatoria.</summary>
public sealed record ConsultarProgramaV1Query(string? Fecha) : IRequest<Resultado<List<CirugiaProgramaV1Response>>>;
