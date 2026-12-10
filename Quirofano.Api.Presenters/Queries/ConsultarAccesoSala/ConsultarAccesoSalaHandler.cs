using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAccesoSala;

public sealed class ConsultarAccesoSalaHandler(IConexiones conexiones, ISalasRepository salas)
    : IRequestHandler<ConsultarAccesoSalaQuery, Resultado<AccesoSalaResponse>>
{
    public async Task<Resultado<AccesoSalaResponse>> Handle(ConsultarAccesoSalaQuery query, CancellationToken cancelacion)
    {
        if (!ReglasSala.ClaveCabe(query.ClaveSala))
        {
            return NoEncontrada(query.ClaveSala);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var acceso = await salas.ConsultarAccesoAsync(conexion, query.ClaveSala, query.PersonalUuid, cancelacion);

        return acceso is null
            ? NoEncontrada(query.ClaveSala)
            : Resultado<AccesoSalaResponse>.Exito(new AccesoSalaResponse(
                acceso.ClaveSala, query.PersonalUuid, acceso.FolioCirugia is not null, acceso.FolioCirugia));
    }

    private static Resultado<AccesoSalaResponse> NoEncontrada(string claveSala) =>
        Resultado<AccesoSalaResponse>.Fallo(TipoFalla.NoEncontrado, [ReglasSala.SalaNoEncontrada(claveSala)]);
}
