using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Commands;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarFichaCirugia;

public sealed class ConsultarFichaCirugiaHandler(IConexiones conexiones, IFichaCirugiaRepository fichas)
    : IRequestHandler<ConsultarFichaCirugiaQuery, Resultado<FichaCirugiaResponse>>
{
    public async Task<Resultado<FichaCirugiaResponse>> Handle(ConsultarFichaCirugiaQuery query, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirLecturaAsync(cancelacion);
        var ficha = ReglasCirugiaSegura.FolioCabe(query.FolioCirugia)
            ? await fichas.ObtenerAsync(conexion, query.FolioCirugia, cancelacion)
            : null;
        return ficha is null
            ? ReglasCirugiaSegura.NoEncontrada<FichaCirugiaResponse>(query.FolioCirugia)
            : Resultado<FichaCirugiaResponse>.Exito(ARespuesta(ficha));
    }

    private static FichaCirugiaResponse ARespuesta(FichaDeCirugia ficha) => new(
        ficha.Folio,
        ficha.PacienteUuid,
        ficha.ClaveSala,
        ficha.Procedimiento,
        ficha.TipoCirugia,
        ficha.InicioProgramado,
        ficha.FinProgramado,
        ficha.Estado,
        Motivo(ficha),
        new AvanceCirugiaResponse(
            ficha.RolesEquipo,
            ficha.Encargado,
            ficha.ResultadoVerificacion,
            CirugiaSegura.Fases.Where(ficha.Fases.Contains).ToList(),
            ficha.ConteoRegistrado,
            ficha.AnestesiaRegistrada,
            ficha.NotaRegistrada,
            ficha.FolioIngreso is not null),
        new FoliosCirugiaResponse(
            ficha.FolioSolicitud,
            ficha.ModuloOrigen,
            ficha.FolioReferencia,
            ficha.FolioReservaCama,
            ficha.FolioIngreso,
            ficha.Sangre,
            ficha.Despachos,
            ficha.EstudiosImagen,
            ficha.DocumentoNota,
            ficha.DocumentoAnestesia,
            ficha.DocumentosIncidencias));

    /// <summary>
    /// El código de la cancelación o de la última suspensión; una cirugía reactivada no muestra el
    /// anterior.
    /// </summary>
    private static string? Motivo(FichaDeCirugia ficha) =>
        ficha.Estado == EstadosCirugia.Suspendida ? CodigoSuspension(ficha.MotivoSuspension) : ficha.MotivoCancelacion;

    /// <summary>
    /// Lo que no es del catálogo lo escribió la verificación: la ficha la ve todo el personal y los
    /// puntos que fallaron solo quien puede consultar la verificación.
    /// </summary>
    private static string? CodigoSuspension(string? motivo) =>
        motivo is null || MovimientosCirugia.Motivos.Contains(motivo) ? motivo : MovimientosCirugia.MotivoVerificacionNoApta;
}
