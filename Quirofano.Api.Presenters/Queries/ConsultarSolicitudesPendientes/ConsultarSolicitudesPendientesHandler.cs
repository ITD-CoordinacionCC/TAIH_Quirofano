using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSolicitudesPendientes;

public sealed class ConsultarSolicitudesPendientesHandler(IConexiones conexiones, ISolicitudesRepository solicitudes)
    : IRequestHandler<ConsultarSolicitudesPendientesQuery, Resultado<List<SolicitudResponse>>>
{
    public async Task<Resultado<List<SolicitudResponse>>> Handle(
        ConsultarSolicitudesPendientesQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var pendientes = await solicitudes.ConsultarPendientesAsync(conexion, cancelacion);
        return Resultado<List<SolicitudResponse>>.Exito(
            pendientes.ConvertAll(ReglasSolicitud.ARespuesta).OrderBy(s => s.Prioridad).ToList());
    }
}
