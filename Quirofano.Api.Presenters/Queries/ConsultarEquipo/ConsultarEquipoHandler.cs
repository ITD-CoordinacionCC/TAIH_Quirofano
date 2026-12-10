using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEquipo;

public sealed class ConsultarEquipoHandler(IConexiones conexiones, ICirugiaSeguraRepository cirugias, IEquipoQuirurgicoRepository equipo)
    : IRequestHandler<ConsultarEquipoQuery, Resultado<List<IntegranteEquipoResponse>>>
{
    public async Task<Resultado<List<IntegranteEquipoResponse>>> Handle(ConsultarEquipoQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await cirugias.ObtenerCirugiaAsync(conexion, null, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<List<IntegranteEquipoResponse>>(query.FolioCirugia);
        }

        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        return Resultado<List<IntegranteEquipoResponse>>.Exito(
            integrantes.ConvertAll(integrante => ReglasEquipo.ARespuesta(cirugia.Folio, integrante)));
    }
}
