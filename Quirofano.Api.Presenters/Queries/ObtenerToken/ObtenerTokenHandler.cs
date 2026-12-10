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
    private static readonly ErrorResultado FaltanCredenciales =
        new(CodigosError.CredencialesRequeridas, Mensajes.FaltanCredenciales);

    private static readonly ErrorResultado CredencialesInvalidas =
        new(CodigosError.CredencialesInvalidas, Mensajes.CredencialesInvalidas);

    public async Task<Resultado<TokenResponse>> Handle(ObtenerTokenQuery query, CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(query.ClientId) || string.IsNullOrWhiteSpace(query.ClientSecret))
        {
            return Resultado<TokenResponse>.Fallo(TipoFalla.Validacion, [FaltanCredenciales]);
        }

        if (query.ClientId.Length > Cuenta.ColumnaClientId.Tamano
            || query.ClientSecret.Length > Cuenta.SecretoLongitudMaxima)
        {
            return Resultado<TokenResponse>.Fallo(TipoFalla.NoAutenticado, [CredencialesInvalidas]);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cuenta = await cuentas.ObtenerPorCredencialesAsync(
            conexion, query.ClientId, query.ClientSecret, cancelacion);

        return cuenta is null
            ? Resultado<TokenResponse>.Fallo(TipoFalla.NoAutenticado, [CredencialesInvalidas])
            : Resultado<TokenResponse>.Exito(generadorToken.Generar(cuenta));
    }
}
