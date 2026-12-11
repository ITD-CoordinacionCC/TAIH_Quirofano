using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAccesos;

public sealed class ConsultarAccesosHandler(IConexiones conexiones, IAccesosRepository accesos)
    : IRequestHandler<ConsultarAccesosQuery, Resultado<List<AccesoResponse>>>
{
    public async Task<Resultado<List<AccesoResponse>>> Handle(ConsultarAccesosQuery query, CancellationToken cancelacion)
    {
        var rango = Validar(query.Desde, query.Hasta);
        if (rango is null)
        {
            return Resultado<List<AccesoResponse>>.Fallo(
                TipoFalla.Validacion, [new ErrorResultado(CodigosError.RangoFechasInvalido, Mensajes.RangoFechasInvalido)]);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var registrados = await accesos.ConsultarAsync(conexion, rango, cancelacion);
        return Resultado<List<AccesoResponse>>.Exito(registrados.ConvertAll(ARespuesta));
    }

    /// <summary>Las dos fechas son obligatorias, con el formato del contrato, y desde no pasa de hasta.</summary>
    private static RangoAccesos? Validar(string? desde, string? hasta)
    {
        var desdeValida = DateTime.TryParseExact(
            desde, BitacoraAccesos.FormatoFechaHora, CultureInfo.InvariantCulture, DateTimeStyles.None, out var inicio);
        var hastaValida = DateTime.TryParseExact(
            hasta, BitacoraAccesos.FormatoFechaHora, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fin);
        return desdeValida && hastaValida && inicio <= fin ? new RangoAccesos(inicio, fin) : null;
    }

    private static AccesoResponse ARespuesta(AccesoApi acceso) => new(
        acceso.Fecha, acceso.Usuario, acceso.Rol, acceso.Metodo, acceso.Ruta, acceso.CodigoRespuesta, acceso.Ip);
}
