using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarPrograma;

public sealed class ConsultarProgramaHandler(IConexiones conexiones, IProgramaRepository programa, IHoraLocal hora)
    : IRequestHandler<ConsultarProgramaQuery, Resultado<ProgramaQuirurgicoResponse>>,
      IRequestHandler<ConsultarProgramaV1Query, Resultado<List<CirugiaProgramaV1Response>>>
{
    public async Task<Resultado<ProgramaQuirurgicoResponse>> Handle(ConsultarProgramaQuery query, CancellationToken cancelacion)
    {
        var fecha = query.Fecha ?? hora.Ahora().ToString(ProgramaQuirurgico.FormatoFecha, CultureInfo.InvariantCulture);
        var (filtro, errores) = ReglasPrograma.Validar(fecha, query.ClaveSala, query.Estado);
        if (filtro is null)
        {
            return Resultado<ProgramaQuirurgicoResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugias = await programa.ConsultarAsync(conexion, filtro, cancelacion);
        return Resultado<ProgramaQuirurgicoResponse>.Exito(new ProgramaQuirurgicoResponse(
            filtro.Fecha, filtro.ClaveSala, filtro.Estado, cirugias.ConvertAll(ReglasPrograma.ARespuesta)));
    }

    public async Task<Resultado<List<CirugiaProgramaV1Response>>> Handle(ConsultarProgramaV1Query query, CancellationToken cancelacion)
    {
        var (filtro, errores) = ReglasPrograma.Validar(query.Fecha, null, null);
        if (filtro is null)
        {
            return Resultado<List<CirugiaProgramaV1Response>>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugias = await programa.ConsultarAsync(conexion, filtro, cancelacion);
        return Resultado<List<CirugiaProgramaV1Response>>.Exito(cirugias.ConvertAll(ReglasPrograma.ARespuestaV1));
    }
}
