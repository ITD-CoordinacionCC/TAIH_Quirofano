using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSalas;

public sealed class ConsultarSalasHandler(IConexiones conexiones, ISalasRepository salas)
    : IRequestHandler<ConsultarSalasQuery, Resultado<List<SalaResponse>>>
{
    public async Task<Resultado<List<SalaResponse>>> Handle(ConsultarSalasQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var lista = await salas.ConsultarAsync(conexion, cancelacion);
        return Resultado<List<SalaResponse>>.Exito(lista.ConvertAll(ReglasSala.ARespuesta));
    }
}
