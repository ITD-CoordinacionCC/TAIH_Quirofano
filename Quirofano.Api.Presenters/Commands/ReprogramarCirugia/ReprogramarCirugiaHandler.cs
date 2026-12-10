using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.ReprogramarCirugia;

/// <summary>
/// Cambia la sala y el horario en una transacción y registra el movimiento, que el módulo de
/// origen ve como ultimoMovimiento (REC-001). La cirugía conserva su duración; la base rechaza el
/// empalme con otra cirugía activa de la sala (QX-04.1).
/// </summary>
public sealed class ReprogramarCirugiaHandler(
    IConexiones conexiones, IProgramacionCirugiaRepository programacion, ICirugiasRepository cirugias, IHoraLocal hora)
    : IRequestHandler<ReprogramarCirugiaCommand, Resultado<ProgramacionCirugiaResponse>>
{
    public async Task<Resultado<ProgramacionCirugiaResponse>> Handle(ReprogramarCirugiaCommand command, CancellationToken cancelacion)
    {
        var datos = command.Datos;
        var ahora = hora.Ahora();
        var errores = ReglasProgramacion.Validar(new ProgramarCirugiaRequest(datos.ClaveSala, datos.InicioProgramado), ahora);
        if (ReglasMovimientos.ValidarMotivo(datos.Motivo) is { } motivoInvalido)
        {
            errores.Add(motivoInvalido);
        }

        if (errores.Count > 0)
        {
            return Resultado<ProgramacionCirugiaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await programacion.ObtenerAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        var rechazo = ReglasMovimientos.Validar(cirugia, command.FolioCirugia, MovimientosCirugia.EstadosQuePermitenReprogramar);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var salaId = await cirugias.ObtenerSalaIdAsync(transaccion, datos.ClaveSala!, cancelacion);
        if (salaId is null)
        {
            return ReglasCirugiaSegura.Falla<ProgramacionCirugiaResponse>(
                TipoFalla.NoEncontrado, CodigosError.SalaNoEncontrada, Mensajes.SalaNoEncontrada, datos.ClaveSala!);
        }

        var inicio = datos.InicioProgramado!.Value;
        var fin = inicio + (cirugia!.FinProgramado - cirugia.InicioProgramado);
        if (!await programacion.ReprogramarAsync(transaccion, cirugia.Id, salaId.Value, inicio, fin, cancelacion))
        {
            return ReglasMovimientos.SalaOcupada(datos.ClaveSala!, inicio, fin);
        }

        var movimiento = new MovimientoCirugia
        {
            CirugiaId = cirugia.Id, Tipo = MovimientosCirugia.Reprogramacion, Motivo = datos.Motivo!, Fecha = ahora,
        };
        await programacion.RegistrarMovimientoAsync(transaccion, movimiento, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<ProgramacionCirugiaResponse>.Exito(new ProgramacionCirugiaResponse(
            cirugia.Folio, cirugia.Estado, datos.ClaveSala!, inicio, fin, null,
            new MovimientoResponse(movimiento.Tipo, movimiento.Motivo, movimiento.Fecha)));
    }
}
