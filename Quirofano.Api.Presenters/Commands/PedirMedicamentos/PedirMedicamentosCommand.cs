using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirMedicamentos;

/// <summary>QX-22.1: el anestesiólogo pide a Farmacia los medicamentos de la cirugía.</summary>
/// <param name="Usuario">El personalUuid de quien pide.</param>
public sealed record PedirMedicamentosCommand(string FolioCirugia, PedirMedicamentosRequest Datos, string Usuario)
    : IRequest<Resultado<DespachoFarmaciaResponse>>;
