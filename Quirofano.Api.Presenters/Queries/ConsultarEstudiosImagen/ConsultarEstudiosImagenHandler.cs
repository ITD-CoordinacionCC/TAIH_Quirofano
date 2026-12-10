using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEstudiosImagen;

public sealed class ConsultarEstudiosImagenHandler(IConexiones conexiones, IEstudiosImagenRepository estudios, IEquipoQuirurgicoRepository equipo)
    : IRequestHandler<ConsultarEstudiosImagenQuery, Resultado<EstudiosImagenCirugiaResponse>>
{
    public async Task<Resultado<EstudiosImagenCirugiaResponse>> Handle(ConsultarEstudiosImagenQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await estudios.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<EstudiosImagenCirugiaResponse>(query.FolioCirugia);
        }

        var cirujanos = (await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion))
            .Where(integrante => integrante.Rol == RolesEquipo.Cirujano)
            .Select(integrante => new IntegranteEquipoResponse(cirugia.Folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto))
            .ToList();
        var pedidos = await estudios.ConsultarAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<EstudiosImagenCirugiaResponse>.Exito(new EstudiosImagenCirugiaResponse(
            cirugia.Folio, cirugia.Estado, cirujanos, pedidos.ConvertAll(p => ReglasEstudiosImagen.ARespuesta(cirugia.Folio, p))));
    }
}
