using MediatR;

namespace Quirofano.Api.Presenters.Commands.RegistrarAcceso;

/// <summary>
/// REC-003: registra una petición que recibió la API, con su código de respuesta. Usuario y Rol
/// van en null cuando la petición no trae un token válido.
/// </summary>
public sealed record RegistrarAccesoCommand(string? Usuario, string? Rol, string Metodo, string Ruta, int CodigoRespuesta, string? Ip)
    : IRequest;
