using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.CancelarCirugia;

/// <summary>
/// Como la suspensión: Banco de Sangre libera la sangre antes de abrir la transacción, salvo si la
/// cirugía ya estaba suspendida, porque entonces ya la liberó. En la transacción la cirugía queda
/// cancelada con su motivo y la solicitud pasa a CANCELADA, que es lo que ve el módulo de origen
/// (REC-001).
/// </summary>
public sealed class CancelarCirugiaHandler(
    IConexiones conexiones, IProgramacionCirugiaRepository programacion, IBancoSangreCliente bancoSangre)
    : IRequestHandler<CancelarCirugiaCommand, Resultado<ProgramacionCirugiaResponse>>
{
    public async Task<Resultado<ProgramacionCirugiaResponse>> Handle(CancelarCirugiaCommand command, CancellationToken cancelacion)
    {
        if (ReglasMovimientos.ValidarMotivo(command.Datos.Motivo) is { } motivoInvalido)
        {
            return Resultado<ProgramacionCirugiaResponse>.Fallo(TipoFalla.Validacion, [motivoInvalido]);
        }

        var motivo = command.Datos.Motivo!;
        var permitidos = MovimientosCirugia.EstadosQuePermitenCancelar;
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var previa = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await programacion.ObtenerAsync(conexion, null, command.FolioCirugia, cancelacion)
            : null;
        var rechazo = ReglasMovimientos.Validar(previa, command.FolioCirugia, permitidos);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var liberada = previa!.Estado == EstadosCirugia.Suspendida
            || await ReglasMovimientos.LiberarSangreAsync(
                bancoSangre, await programacion.ConsultarFoliosSangreAsync(conexion, previa.Id, cancelacion), motivo, cancelacion);
        if (!liberada)
        {
            return ReglasMovimientos.BancoSangreNoLibero();
        }

        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = (await programacion.ObtenerAsync(conexion, transaccion, command.FolioCirugia, cancelacion))!;
        rechazo = ReglasMovimientos.Validar(cirugia, command.FolioCirugia, permitidos);
        if (rechazo is not null)
        {
            return rechazo;
        }

        await programacion.CambiarEstadoAsync(transaccion, cirugia.Id, EstadosCirugia.Cancelada, motivo, cancelacion);
        await programacion.CancelarSolicitudAsync(transaccion, cirugia.SolicitudId, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<ProgramacionCirugiaResponse>.Exito(new ProgramacionCirugiaResponse(
            cirugia.Folio, EstadosCirugia.Cancelada, cirugia.ClaveSala, cirugia.InicioProgramado, cirugia.FinProgramado, motivo,
            ReglasMovimientos.ARespuesta(cirugia).UltimoMovimiento));
    }
}
