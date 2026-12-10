using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConfirmarEstudioImagen;

/// <summary>Solo se consulta a Imagenología un folio que Quirófano pidió para esa cirugía (ENV-017).</summary>
public sealed class ConfirmarEstudioImagenHandler(IConexiones conexiones, IEstudiosImagenRepository estudios, IImagenologiaCliente imagenologia)
    : IRequestHandler<ConfirmarEstudioImagenQuery, Resultado<ConfirmacionEstudioImagenResponse>>
{
    public async Task<Resultado<ConfirmacionEstudioImagenResponse>> Handle(ConfirmarEstudioImagenQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await estudios.ObtenerCirugiaAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<ConfirmacionEstudioImagenResponse>(query.FolioCirugia);
        }

        var pedido = await ObtenerAsync(conexion, cirugia.Id, query.FolioImagenologia, cancelacion);
        if (pedido is null)
        {
            return ReglasCirugiaSegura.Falla<ConfirmacionEstudioImagenResponse>(
                TipoFalla.NoEncontrado, CodigosError.EstudioImagenNoEncontrado, Mensajes.EstudioImagenNoEncontrado, query.FolioImagenologia, cirugia.Folio);
        }

        var enImagenologia = await imagenologia.ConsultarEstudioAsync(pedido.FolioImagenologia, cancelacion);
        return enImagenologia.Respondio
            ? Resultado<ConfirmacionEstudioImagenResponse>.Exito(ReglasEstudiosImagen.Confirmacion(cirugia.Folio, pedido, enImagenologia.Valor))
            : ReglasCirugiaSegura.Falla<ConfirmacionEstudioImagenResponse>(
                TipoFalla.ServicioExterno, CodigosError.ImagenologiaNoDisponible, Mensajes.ImagenologiaNoRespondio);
    }

    private Task<EstudioImagen?> ObtenerAsync(System.Data.Common.DbConnection conexion, long cirugiaId, string folio, CancellationToken cancelacion) =>
        folio.Length <= EstudiosImagen.FolioMaximo
            ? estudios.ObtenerAsync(conexion, cirugiaId, folio, cancelacion)
            : Task.FromResult<EstudioImagen?>(null);
}
