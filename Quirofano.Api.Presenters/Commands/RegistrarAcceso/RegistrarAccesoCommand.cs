using MediatR;

namespace Quirofano.Api.Presenters.Commands.RegistrarAcceso;

/// <summary>
/// REC-003: registra una petición que recibió la API, con su código de respuesta. Sin un token
/// válido, Usuario va en null y Roles, vacía.
/// </summary>
public sealed record RegistrarAccesoCommand(string? Usuario, List<string> Roles, string Metodo, string Ruta, int CodigoRespuesta, string? Ip)
    : IRequest;
