using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarCirugiaSegura;

public sealed class ConsultarCirugiaSeguraHandler(IConexiones conexiones, ICirugiaSeguraRepository cirugiaSegura)
    : IRequestHandler<ConsultarCirugiaSeguraQuery, Resultado<CirugiaSeguraResponse>>
{
    public async Task<Resultado<CirugiaSeguraResponse>> Handle(ConsultarCirugiaSeguraQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await cirugiaSegura.ObtenerCirugiaAsync(conexion, null, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<CirugiaSeguraResponse>(query.FolioCirugia);
        }

        var registradas = await cirugiaSegura.ConsultarFasesAsync(conexion, null, cirugia.Id, cancelacion);
        var conteo = await cirugiaSegura.ObtenerConteoAsync(conexion, null, cirugia.Id, cancelacion);
        var fases = CirugiaSegura.Fases.ConvertAll(fase =>
        {
            var registrada = registradas.Find(r => r.Fase == fase);
            return new FaseResponse(fase, CirugiaSegura.Puntos[fase], registrada is not null, registrada?.Responsable, registrada?.RegistradaEn);
        });
        return Resultado<CirugiaSeguraResponse>.Exito(new CirugiaSeguraResponse(
            cirugia.Folio,
            cirugia.Estado,
            fases.Find(fase => !fase.Registrada)?.Fase,
            fases,
            conteo is null ? null : ReglasCirugiaSegura.ARespuesta(cirugia.Folio, conteo)));
    }
}
