using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarAnestesia;

public sealed class ConsultarAnestesiaHandler(IConexiones conexiones, IAnestesiaRepository anestesias, IEquipoQuirurgicoRepository equipo)
    : IRequestHandler<ConsultarAnestesiaQuery, Resultado<AnestesiaCirugiaResponse>>
{
    public async Task<Resultado<AnestesiaCirugiaResponse>> Handle(ConsultarAnestesiaQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await anestesias.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<AnestesiaCirugiaResponse>(query.FolioCirugia);
        }

        var anestesiologos = (await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion))
            .Where(integrante => integrante.Rol == RolesEquipo.Anestesiologo)
            .Select(integrante => new IntegranteEquipoResponse(cirugia.Folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto))
            .ToList();
        var registro = await anestesias.ObtenerAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<AnestesiaCirugiaResponse>.Exito(new AnestesiaCirugiaResponse(
            cirugia.Folio,
            cirugia.Estado,
            anestesiologos,
            registro is { } r ? ReglasAnestesia.ARespuesta(cirugia.Folio, r.Anestesia, r.Medicamentos, r.Eventos) : null));
    }
}
