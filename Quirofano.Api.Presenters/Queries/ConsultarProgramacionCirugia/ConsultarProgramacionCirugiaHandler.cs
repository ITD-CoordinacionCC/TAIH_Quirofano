using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarProgramacionCirugia;

public sealed class ConsultarProgramacionCirugiaHandler(IConexiones conexiones, IProgramacionCirugiaRepository programacion)
    : IRequestHandler<ConsultarProgramacionCirugiaQuery, Resultado<ProgramacionCirugiaResponse>>
{
    public async Task<Resultado<ProgramacionCirugiaResponse>> Handle(ConsultarProgramacionCirugiaQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await programacion.ObtenerAsync(conexion, null, query.FolioCirugia, cancelacion)
            : null;
        return cirugia is null
            ? ReglasCirugiaSegura.NoEncontrada<ProgramacionCirugiaResponse>(query.FolioCirugia)
            : Resultado<ProgramacionCirugiaResponse>.Exito(ReglasMovimientos.ARespuesta(cirugia));
    }
}
