using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarProcedimientos;

public sealed class ConsultarProcedimientosHandler(IConexiones conexiones, IProcedimientosRepository procedimientos)
    : IRequestHandler<ConsultarProcedimientosQuery, Resultado<List<ProcedimientoResponse>>>
{
    public async Task<Resultado<List<ProcedimientoResponse>>> Handle(ConsultarProcedimientosQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var catalogo = await procedimientos.ConsultarAsync(conexion, cancelacion);
        return Resultado<List<ProcedimientoResponse>>.Exito(catalogo.ConvertAll(procedimiento => new ProcedimientoResponse(
            procedimiento.ClaveProcedimiento, procedimiento.Nombre, procedimiento.Especialidad, procedimiento.DuracionMinutos)));
    }
}
