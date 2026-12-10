using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ObtenerToken;

public sealed class ObtenerTokenHandler(
    IConexiones conexiones,
    ICuentasRepository cuentas,
    IGeneradorToken generadorToken) : IRequestHandler<ObtenerTokenQuery, Resultado<TokenResponse>>
{
    public async Task<Resultado<TokenResponse>> Handle(ObtenerTokenQuery query, CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(query.ClientId) || string.IsNullOrWhiteSpace(query.ClientSecret))
        {
            return Resultado<TokenResponse>.Fallo(TipoFalla.Validacion, [Mensajes.FaltanCredenciales]);
        }

        if (query.ClientId.Length > Cuenta.ColumnaClientId.Tamano
            || query.ClientSecret.Length > Cuenta.SecretoLongitudMaxima)
        {
            return Resultado<TokenResponse>.Fallo(TipoFalla.NoAutenticado, [Mensajes.CredencialesInvalidas]);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cuenta = await cuentas.ObtenerPorCredencialesAsync(
            conexion, query.ClientId, query.ClientSecret, cancelacion);

        return cuenta is null
            ? Resultado<TokenResponse>.Fallo(TipoFalla.NoAutenticado, [Mensajes.CredencialesInvalidas])
            : Resultado<TokenResponse>.Exito(generadorToken.Generar(cuenta));
    }
}
