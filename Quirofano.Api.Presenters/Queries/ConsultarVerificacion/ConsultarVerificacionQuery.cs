using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarVerificacion;

/// <summary>QX-06.1 a QX-06.4: encargado, puntos, lo que responden los otros módulos y la última verificación.</summary>
public sealed record ConsultarVerificacionQuery(string FolioCirugia) : IRequest<Resultado<VerificacionPreoperatoriaResponse>>;
