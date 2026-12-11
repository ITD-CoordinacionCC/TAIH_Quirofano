namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// Una petición de la bitácora de accesos (REC-003). usuario y rol van en null cuando la petición
/// no trajo un token válido. No lleva el contenido de la petición ni datos de pacientes.
/// </summary>
public sealed record AccesoResponse(
    DateTime Fecha,
    string? Usuario,
    string? Rol,
    string Metodo,
    string Ruta,
    int CodigoRespuesta,
    string? Ip);
