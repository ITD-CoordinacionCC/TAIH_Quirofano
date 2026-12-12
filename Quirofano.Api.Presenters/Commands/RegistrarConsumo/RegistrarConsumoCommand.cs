using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarConsumo;

/// <summary>QX-10.1: la circulante registra un consumo de material, medicamento o una unidad de sangre.</summary>
/// <param name="Usuario">El personalUuid de quien registra.</param>
public sealed record RegistrarConsumoCommand(string FolioCirugia, RegistrarConsumoRequest Datos, string Usuario)
    : IRequest<Resultado<ConsumoResponse>>;
