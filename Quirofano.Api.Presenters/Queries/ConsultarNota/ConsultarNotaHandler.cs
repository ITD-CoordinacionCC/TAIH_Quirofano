using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarNota;

public sealed class ConsultarNotaHandler(
    IConexiones conexiones, INotaPostoperatoriaRepository notas, IEquipoQuirurgicoRepository equipo, ICirugiaSeguraRepository cirugiaSegura)
    : IRequestHandler<ConsultarNotaQuery, Resultado<NotaCirugiaResponse>>
{
    public async Task<Resultado<NotaCirugiaResponse>> Handle(ConsultarNotaQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await notas.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<NotaCirugiaResponse>(query.FolioCirugia);
        }

        var cirujanos = (await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion))
            .Where(integrante => integrante.Rol == RolesEquipo.Cirujano)
            .Select(integrante => new IntegranteEquipoResponse(cirugia.Folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto))
            .ToList();
        var conteo = await cirugiaSegura.ObtenerConteoAsync(conexion, null, cirugia.Id, cancelacion);
        var registrada = await notas.ObtenerAsync(conexion, cirugia.Id, cancelacion);
        return Resultado<NotaCirugiaResponse>.Exito(new NotaCirugiaResponse(
            cirugia.Folio,
            cirugia.Estado,
            cirugia.Procedimiento,
            cirujanos,
            conteo is null ? null : ReglasNota.CuentaGasasCorrecta(conteo),
            conteo is null ? null : ReglasNota.CuentaInstrumentalCorrecta(conteo),
            registrada is { } r ? ReglasNota.ARespuesta(cirugia.Folio, r.Nota, r.Piezas, conteo!) : null));
    }
}
