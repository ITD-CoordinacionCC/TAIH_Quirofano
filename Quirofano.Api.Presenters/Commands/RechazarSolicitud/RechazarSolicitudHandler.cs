using System.Data.Common;
using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RechazarSolicitud;

public sealed class RechazarSolicitudHandler(IConexiones conexiones, ISolicitudesRepository solicitudes)
    : IRequestHandler<RechazarSolicitudCommand, Resultado<SolicitudResponse>>
{
    public async Task<Resultado<SolicitudResponse>> Handle(RechazarSolicitudCommand command, CancellationToken cancelacion)
    {
        if (!ReglasSolicitud.TextoCabe(command.Motivo, SolicitudCirugia.ColumnaMotivoRechazo.Tamano))
        {
            return Resultado<SolicitudResponse>.Fallo(
                TipoFalla.Validacion, [new ErrorResultado(CodigosError.MotivoRechazoInvalido, Mensajes.MotivoRechazoInvalido)]);
        }

        if (command.FolioSolicitud.Length > SolicitudCirugia.ColumnaFolio.Tamano)
        {
            return NoEncontrada(command.FolioSolicitud);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var rechazada = await solicitudes.RechazarAsync(conexion, command.FolioSolicitud, command.Motivo!.Trim(), cancelacion);
        return rechazada is null
            ? await ExplicarAsync(conexion, command.FolioSolicitud, cancelacion)
            : Resultado<SolicitudResponse>.Exito(ReglasSolicitud.ARespuesta(rechazada));
    }

    /// <summary>Si no se rechazó, la solicitud no existe (404) o ya no está pendiente (409).</summary>
    private async Task<Resultado<SolicitudResponse>> ExplicarAsync(
        DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var existente = await solicitudes.ObtenerPorFolioAsync(conexion, folio, cancelacion);
        return existente is null
            ? NoEncontrada(folio)
            : Resultado<SolicitudResponse>.Fallo(TipoFalla.Conflicto, [new ErrorResultado(
                CodigosError.SolicitudNoPendiente,
                string.Format(CultureInfo.InvariantCulture, Mensajes.SolicitudNoPendiente, folio, existente.Estado))]);
    }

    private static Resultado<SolicitudResponse> NoEncontrada(string folio) =>
        Resultado<SolicitudResponse>.Fallo(TipoFalla.NoEncontrado, [new ErrorResultado(
            CodigosError.SolicitudNoEncontrada, string.Format(CultureInfo.InvariantCulture, Mensajes.SolicitudNoEncontrada, folio))]);
}
