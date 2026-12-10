using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.SuspenderCirugia;

/// <summary>
/// Pide a Banco de Sangre que libere la sangre antes de abrir la transacción, para no bloquear la
/// cirugía durante la llamada; después la vuelve a leer bloqueada, revisa que siga en un estado
/// que se puede suspender y guarda el estado y el movimiento juntos.
/// </summary>
public sealed class SuspenderCirugiaHandler(
    IConexiones conexiones, IProgramacionCirugiaRepository programacion, IBancoSangreCliente bancoSangre, IHoraLocal hora)
    : IRequestHandler<SuspenderCirugiaCommand, Resultado<ProgramacionCirugiaResponse>>
{
    public async Task<Resultado<ProgramacionCirugiaResponse>> Handle(SuspenderCirugiaCommand command, CancellationToken cancelacion)
    {
        if (ReglasMovimientos.ValidarMotivo(command.Datos.Motivo) is { } motivoInvalido)
        {
            return Resultado<ProgramacionCirugiaResponse>.Fallo(TipoFalla.Validacion, [motivoInvalido]);
        }

        var motivo = command.Datos.Motivo!;
        var permitidos = MovimientosCirugia.EstadosQuePermitenSuspender;
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var previa = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await programacion.ObtenerAsync(conexion, null, command.FolioCirugia, cancelacion)
            : null;
        var rechazo = ReglasMovimientos.Validar(previa, command.FolioCirugia, permitidos);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var folios = await programacion.ConsultarFoliosSangreAsync(conexion, previa!.Id, cancelacion);
        if (!await ReglasMovimientos.LiberarSangreAsync(bancoSangre, folios, motivo, cancelacion))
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

        var movimiento = new MovimientoCirugia { CirugiaId = cirugia.Id, Tipo = MovimientosCirugia.Suspension, Motivo = motivo, Fecha = hora.Ahora() };
        await programacion.CambiarEstadoAsync(transaccion, cirugia.Id, EstadosCirugia.Suspendida, null, cancelacion);
        await programacion.RegistrarMovimientoAsync(transaccion, movimiento, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<ProgramacionCirugiaResponse>.Exito(new ProgramacionCirugiaResponse(
            cirugia.Folio, EstadosCirugia.Suspendida, cirugia.ClaveSala, cirugia.InicioProgramado, cirugia.FinProgramado, null,
            new MovimientoResponse(movimiento.Tipo, movimiento.Motivo, movimiento.Fecha)));
    }
}
