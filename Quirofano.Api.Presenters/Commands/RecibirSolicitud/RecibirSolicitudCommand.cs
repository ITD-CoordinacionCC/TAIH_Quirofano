using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RecibirSolicitud;

/// <summary>QX-02.1 a QX-02.4: recibir una solicitud de Consulta Externa, Urgencias o Piso.</summary>
/// <param name="ModuloCuenta">El claim modulo del token de la cuenta de servicio.</param>
public sealed record RecibirSolicitudCommand(string? ModuloCuenta, RecibirSolicitudRequest Datos)
    : IRequest<Resultado<SolicitudRecibidaResponse>>;
