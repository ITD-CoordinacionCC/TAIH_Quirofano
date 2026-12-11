using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarBitacora;

/// <summary>QX-15.6: el reporte de la bitácora por fecha (sin fecha, hoy), sala, equipo o tipo de acción.</summary>
public sealed record ConsultarBitacoraQuery(string? Fecha, string? ClaveSala, string? Equipo, string? Tipo) : IRequest<Resultado<BitacoraResponse>>;
