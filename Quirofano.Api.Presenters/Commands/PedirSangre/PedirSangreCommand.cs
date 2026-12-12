using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirSangre;

/// <summary>QX-11.1: el anestesiólogo pide sangre urgente durante la cirugía, además de la reserva.</summary>
/// <param name="Usuario">El personalUuid de quien pide.</param>
public sealed record PedirSangreCommand(string FolioCirugia, PedirSangreRequest Datos, string Usuario)
    : IRequest<Resultado<PedidoSangreResponse>>;
