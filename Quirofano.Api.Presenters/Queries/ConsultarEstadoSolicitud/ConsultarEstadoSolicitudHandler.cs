using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEstadoSolicitud;

public sealed class ConsultarEstadoSolicitudHandler(IConexiones conexiones, ISolicitudesRepository solicitudes)
    : IRequestHandler<ConsultarEstadoSolicitudQuery, Resultado<EstadoSolicitudResponse>>
{
    public async Task<Resultado<EstadoSolicitudResponse>> Handle(ConsultarEstadoSolicitudQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var estado = query.FolioSolicitud.Length <= SolicitudCirugia.ColumnaFolio.Tamano
            ? await solicitudes.ConsultarEstadoAsync(conexion, query.FolioSolicitud, Modulos(query.ModuloCuenta), cancelacion)
            : null;
        return estado is null
            ? Resultado<EstadoSolicitudResponse>.Fallo(TipoFalla.NoEncontrado, [new ErrorResultado(
                CodigosError.SolicitudNoEncontrada,
                string.Format(CultureInfo.InvariantCulture, Mensajes.SolicitudNoEncontrada, query.FolioSolicitud))])
            : Resultado<EstadoSolicitudResponse>.Exito(ARespuesta(estado));
    }

    /// <summary>Piso manda con PH o con HOS: ve las solicitudes de los dos códigos.</summary>
    private static List<string> Modulos(string? moduloCuenta) =>
        Solicitudes.CodigosPiso.Contains(moduloCuenta ?? string.Empty) ? Solicitudes.CodigosPiso : [moduloCuenta ?? string.Empty];

    private static EstadoSolicitudResponse ARespuesta(EstadoSolicitud estado) => new(
        estado.FolioSolicitud,
        estado.FolioReferencia,
        estado.Estado,
        estado.MotivoRechazo,
        estado.FolioCirugia is null
            ? null
            : new CirugiaSolicitudResponse(
                estado.FolioCirugia,
                estado.EstadoCirugia!,
                estado.ClaveSala!,
                estado.InicioProgramado!.Value,
                estado.FinProgramado!.Value,
                estado.TipoMovimiento is null
                    ? null
                    : new MovimientoResponse(estado.TipoMovimiento, estado.MotivoMovimiento!, estado.FechaMovimiento!.Value)));
}
