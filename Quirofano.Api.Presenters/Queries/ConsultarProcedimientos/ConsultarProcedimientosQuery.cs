using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarProcedimientos;

/// <summary>QX-03.2: catálogo de procedimientos con su duración estándar (REC-001).</summary>
public sealed record ConsultarProcedimientosQuery : IRequest<Resultado<List<ProcedimientoResponse>>>;
