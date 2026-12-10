using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarConsumos;

public sealed class ConsultarConsumosHandler(IConexiones conexiones, IConsumosRepository consumos, IEquipoQuirurgicoRepository equipo)
    : IRequestHandler<ConsultarConsumosQuery, Resultado<ConsumosCirugiaResponse>>
{
    public async Task<Resultado<ConsumosCirugiaResponse>> Handle(ConsultarConsumosQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await consumos.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<ConsumosCirugiaResponse>(query.FolioCirugia);
        }

        var circulantes = (await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion))
            .Where(integrante => integrante.Rol == RolesEquipo.Circulante)
            .Select(integrante => new IntegranteEquipoResponse(cirugia.Folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto))
            .ToList();
        var registrados = await consumos.ConsultarAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<ConsumosCirugiaResponse>.Exito(new ConsumosCirugiaResponse(
            cirugia.Folio, cirugia.Estado, circulantes, registrados.ConvertAll(c => ReglasConsumos.ARespuesta(cirugia.Folio, c))));
    }
}
