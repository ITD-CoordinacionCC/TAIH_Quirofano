using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarRequisiciones;

/// <summary>QX-18.1: los pedidos de reposición más recientes, con el folio de Almacén.</summary>
public sealed record ConsultarRequisicionesQuery : IRequest<Resultado<List<RequisicionResponse>>>;
