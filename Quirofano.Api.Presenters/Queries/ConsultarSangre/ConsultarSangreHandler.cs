using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarSangre;

public sealed class ConsultarSangreHandler(IConexiones conexiones, ISangreTransoperatoriaRepository sangre)
    : IRequestHandler<ConsultarSangreQuery, Resultado<SangreCirugiaResponse>>
{
    public async Task<Resultado<SangreCirugiaResponse>> Handle(ConsultarSangreQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await sangre.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<SangreCirugiaResponse>(query.FolioCirugia);
        }

        var pedidos = await sangre.ConsultarPedidosAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<SangreCirugiaResponse>.Exito(new SangreCirugiaResponse(
            cirugia.Folio, cirugia.Estado, cirugia.FolioBancoSangre is not null, pedidos.ConvertAll(p => ReglasSangre.ARespuesta(cirugia.Folio, p))));
    }
}
