using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarConsumo;

/// <summary>QX-10.1: la circulante registra un consumo de material, medicamento o una unidad de sangre.</summary>
/// <param name="Usuario">El client_id de quien registra (el sub del token).</param>
public sealed record RegistrarConsumoCommand(string FolioCirugia, RegistrarConsumoRequest Datos, string Usuario)
    : IRequest<Resultado<ConsumoResponse>>;
