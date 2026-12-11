using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarAccionBitacora;

/// <summary>QX-15.1: registra una acción en la bitácora; el responsable es el usuario, con su rol.</summary>
public sealed record RegistrarAccionBitacoraCommand(RegistrarAccionBitacoraRequest Datos, string Usuario, string Rol)
    : IRequest<Resultado<AccionBitacoraResponse>>;
