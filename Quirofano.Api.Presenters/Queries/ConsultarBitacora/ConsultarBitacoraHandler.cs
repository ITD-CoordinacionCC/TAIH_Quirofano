using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarBitacora;

public sealed class ConsultarBitacoraHandler(IConexiones conexiones, IBitacoraRepository bitacora, IHoraLocal hora)
    : IRequestHandler<ConsultarBitacoraQuery, Resultado<BitacoraResponse>>
{
    public async Task<Resultado<BitacoraResponse>> Handle(ConsultarBitacoraQuery query, CancellationToken cancelacion)
    {
        var fecha = query.Fecha ?? hora.Ahora().ToString(ProgramaQuirurgico.FormatoFecha, CultureInfo.InvariantCulture);
        var (filtro, errores) = ReglasBitacora.ValidarFiltro(fecha, query.ClaveSala, query.Equipo, query.Tipo);
        if (filtro is null)
        {
            return Resultado<BitacoraResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var acciones = await bitacora.ConsultarAsync(conexion, filtro, cancelacion);
        return Resultado<BitacoraResponse>.Exito(new BitacoraResponse(
            filtro.Fecha, filtro.ClaveSala, filtro.Equipo, filtro.Tipo, acciones.ConvertAll(ReglasBitacora.ARespuesta)));
    }
}
