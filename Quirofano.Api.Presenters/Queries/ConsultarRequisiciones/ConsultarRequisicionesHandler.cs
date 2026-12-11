using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarRequisiciones;

public sealed class ConsultarRequisicionesHandler(IConexiones conexiones, IRequisicionesRepository requisiciones)
    : IRequestHandler<ConsultarRequisicionesQuery, Resultado<List<RequisicionResponse>>>
{
    public async Task<Resultado<List<RequisicionResponse>>> Handle(ConsultarRequisicionesQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var recientes = await requisiciones.ConsultarRecientesAsync(conexion, cancelacion);
        return Resultado<List<RequisicionResponse>>.Exito(recientes.ConvertAll(ReglasRequisicion.ARespuesta));
    }
}
