using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarVerificacion;

/// <summary>Los otros módulos solo se consultan mientras la cirugía está programada, que es cuando se puede verificar.</summary>
public sealed class ConsultarVerificacionHandler(
    IConexiones conexiones, IVerificacionRepository verificaciones, IEquipoQuirurgicoRepository equipos,
    IAntecedentesPreoperatorios antecedentes)
    : IRequestHandler<ConsultarVerificacionQuery, Resultado<VerificacionPreoperatoriaResponse>>
{
    public async Task<Resultado<VerificacionPreoperatoriaResponse>> Handle(ConsultarVerificacionQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await verificaciones.ObtenerCirugiaAsync(conexion, null, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<VerificacionPreoperatoriaResponse>(query.FolioCirugia);
        }

        var ultima = await verificaciones.ObtenerUltimaAsync(conexion, cirugia.Id, cancelacion);
        var consultados = cirugia.Estado == EstadosCirugia.Programada ? await antecedentes.ConsultarAsync(cirugia, cancelacion) : null;
        var equipo = await equipos.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        return Resultado<VerificacionPreoperatoriaResponse>.Exito(new VerificacionPreoperatoriaResponse(
            cirugia.Folio,
            cirugia.Estado,
            cirugia.Encargado,
            ReglasVerificacion.Candidatos(equipo),
            Verificacion.Puntos,
            consultados,
            ultima is { } registrada
                ? ReglasVerificacion.ARespuesta(cirugia.Folio, cirugia.Estado, registrada.Verificacion, registrada.Puntos)
                : null));
    }
}
