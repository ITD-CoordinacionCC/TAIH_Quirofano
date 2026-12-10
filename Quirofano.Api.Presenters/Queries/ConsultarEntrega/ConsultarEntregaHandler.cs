using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarEntrega;

public sealed class ConsultarEntregaHandler(IConexiones conexiones, IEntregaRepository entregas, IEquipoQuirurgicoRepository equipo)
    : IRequestHandler<ConsultarEntregaQuery, Resultado<EntregaCirugiaResponse>>
{
    public async Task<Resultado<EntregaCirugiaResponse>> Handle(ConsultarEntregaQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await entregas.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<EntregaCirugiaResponse>(query.FolioCirugia);
        }

        var circulantes = (await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion))
            .Where(integrante => integrante.Rol == RolesEquipo.Circulante)
            .Select(integrante => new IntegranteEquipoResponse(cirugia.Folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto))
            .ToList();
        var entrega = await entregas.ObtenerAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<EntregaCirugiaResponse>.Exito(new EntregaCirugiaResponse(
            cirugia.Folio,
            cirugia.Estado,
            circulantes,
            entrega is null ? null : ReglasEntrega.ARespuesta(cirugia.Folio, cirugia.FolioReservaCama, entrega)));
    }
}
